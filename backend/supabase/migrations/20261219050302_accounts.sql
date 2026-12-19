-- Only the Edge Function can reserve a command. No credential enters this RPC.
create function public.account_command(p_user uuid, p_endpoint text, p jsonb,
    p_phase text, p_nonce uuid default null)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
    k uuid := (p->>'idempotencyKey')::uuid;
    digest text := encode(sha256(convert_to(p::text,'UTF8')),'hex');
    prior public.command_log;
    c public.classes;
    sid uuid := (p->>'studentId')::uuid;
    cid uuid := (p->>'classId')::uuid;
    n uuid := gen_random_uuid();
    plan jsonb;
    items jsonb := '[]';
    row_data jsonb;
    a jsonb;
    names text[];
    uname text;
    suffix int;
    slots int[];
    idx int := 0;
    land uuid;
    starting jsonb;
    result jsonb := '[]';
begin
    if p_endpoint not in ('accounts-create','accounts-reset-pin','accounts-set-status')
       or k is null or p_phase not in ('prepare','finish','abort') then
        return '{"error":"VALIDATION_FAILED"}';
    end if;
    -- Serialize keys even across classes. The class lock also protects slot allocation.
    perform pg_advisory_xact_lock(hashtextextended(p_user::text||k::text,0));
    select * into prior from public.command_log where user_id=p_user and idempotency_key=k for update;
    if found and (prior.endpoint<>p_endpoint or prior.request_hash<>digest) then
        return '{"error":"IDEMPOTENCY_MISMATCH"}';
    end if;
    plan := prior.response;
    if p_phase='abort' and plan ? 'nonce' and (plan->>'nonce')::uuid=p_nonce then
        -- Only return Auth IDs allocated by this reservation, even after a lost POST response.
        select coalesce(jsonb_agg(u.id),'[]') into result
        from jsonb_array_elements(plan->'accounts') e
        join auth.users u on u.id=(e->>'studentId')::uuid and u.email=e->>'email'
        where not exists(select from public.students s where s.id=u.id);
        if result='[]'::jsonb then
            delete from public.command_log where user_id=p_user and idempotency_key=k;
        else
            -- Keep IDs until Auth confirms deletion so a retry can resume cleanup.
            update public.command_log set response=plan || '{"aborting":true}'::jsonb
                where user_id=p_user and idempotency_key=k;
        end if;
        return jsonb_build_object('cleanup',result);
    end if;
    if p_endpoint<>'accounts-create' then
        select class_id into cid from public.students where id=sid;
    end if;
    select * into c from public.classes where id=cid and teacher_id=p_user and archived_at is null for update;
    if not found then return '{"error":"FORBIDDEN"}'; end if;
    if plan is not null and not (plan ? 'nonce') then
        return jsonb_build_object('response',plan);
    end if;

    if p_phase='prepare' then
        if plan is not null then
            if not (plan ? 'aborting') and prior.created_at>now()-interval '2 minutes' then
                return '{"error":"RATE_LIMITED"}';
            end if;
            -- A crashed worker cannot subsequently finish with its stale nonce.
            return jsonb_build_object('expired',plan->>'nonce');
        end if;
        plan := jsonb_build_object('nonce',n);
        if p_endpoint='accounts-create' then
            if not exists(select from public.regions where class_id=cid) then return '{"error":"INTERNAL"}'; end if;
            if jsonb_array_length(p->'students') + (select count(*) from public.students where class_id=cid)>16 then
                return '{"error":"REGION_FULL"}';
            end if;
            -- Reserve explicit names first, including those later in the batch.
            select array_agg(e->>'username') into names from jsonb_array_elements(p->'students') e where e ? 'username';
            if exists(select from public.students where username=any(names))
                or exists(select from unnest(names) x group by x having count(*)>1) then
                return '{"error":"USERNAME_TAKEN"}';
            end if;
            for row_data in select * from jsonb_array_elements(p->'students') loop
                uname := row_data->>'username';
                if uname is null then
                    uname := row_data->>'base';
                    suffix := 1;
                    while uname=any(names) or exists(select from public.students where username=uname) loop
                        suffix := suffix+1;
                        uname := left(row_data->>'base',24-length(suffix::text))||suffix;
                    end loop;
                    names := array_append(names,uname);
                end if;
                items := items || jsonb_build_object('studentId',gen_random_uuid(),'username',uname,
                    'email',uname||'@'||c.slug||'.dtt.invalid');
            end loop;
            plan := plan || jsonb_build_object('accounts',items);
        else
            plan := plan || jsonb_build_object('studentId',sid,'status',p->>'status');
        end if;
        insert into public.command_log(user_id,idempotency_key,endpoint,request_hash,response)
            values(p_user,k,p_endpoint,digest,plan);
        return plan;
    end if;

    if p_phase<>'finish' or p_endpoint<>'accounts-create' or p_nonce is null or plan ? 'aborting'
        or (plan->>'nonce')::uuid is distinct from p_nonce then return '{"error":"VERSION_CONFLICT"}'; end if;
    select array_agg(x order by x) into slots from generate_series(1,16) x
        where not exists(select from public.students where class_id=cid and region_slot=x);
    if coalesce(cardinality(slots),0)<jsonb_array_length(plan->'accounts') then return '{"error":"REGION_FULL"}'; end if;
    select value->'starting' into starting from public.app_config where key='island.catalog';
    if coalesce(jsonb_array_length(starting),0)=0 then return '{"error":"INTERNAL"}'; end if;
    for a in select * from jsonb_array_elements(plan->'accounts') loop
        sid := (a->>'studentId')::uuid;
        if not exists(select from auth.users where id=sid and email=a->>'email') then
            raise exception 'Missing Auth account';
        end if;
        insert into public.students(id,class_id,username,display_name,region_slot)
            values(sid,cid,a->>'username',p->'students'->idx->>'displayName',slots[idx+1]);
        insert into public.wallets(student_id) values(sid);
        insert into public.islands(student_id) values(sid) returning id into land;
        insert into public.buildings(island_id,type,level,cell_x,cell_y,rotation,invested,is_starting)
            select land,b->>'type',(b->>'level')::int,(b#>>'{cell,0}')::int,(b#>>'{cell,1}')::int,
                (b->>'rotation')::int,0,true from jsonb_array_elements(starting) b;
        result := result || ((a-'email') || '{"pin":null,"alreadyCreated":true}'::jsonb);
        idx := idx+1;
    end loop;
    update public.command_log set response=result where user_id=p_user and idempotency_key=k;
    return jsonb_build_object('response',result);
exception when unique_violation then
    return '{"error":"USERNAME_TAKEN"}';
end;
$$;
revoke execute on function public.account_command(uuid,text,jsonb,text,uuid) from public,anon,authenticated;
grant execute on function public.account_command(uuid,text,jsonb,text,uuid) to service_role;

create index account_pending_nonce_idx on public.command_log ((response->>'nonce'))
    where endpoint in ('accounts-reset-pin','accounts-set-status') and response ? 'nonce';

-- Admin PUT updates app_metadata and password/ban in the same Auth transaction.
-- Consume the marker before storage. A rollback also rolls back the command receipt.
create function app.apply_account_change() returns trigger language plpgsql security definer set search_path = '' as $$
declare
    cmd public.command_log;
    uname text;
    target text;
    receipt jsonb;
begin
    select * into strict cmd from public.command_log
        where endpoint in ('accounts-reset-pin','accounts-set-status')
          and response ? 'nonce'
          and response->>'nonce'=new.raw_app_meta_data->>'dtt_account_command'
          and response->>'studentId'=new.id::text for update;
    new.raw_app_meta_data := new.raw_app_meta_data-'dtt_account_command';
    select s.username into strict uname from public.students s join public.classes c on c.id=s.class_id
        where s.id=new.id and c.teacher_id=cmd.user_id and c.archived_at is null for update of c;
    if cmd.endpoint='accounts-reset-pin' then
        delete from app.login_limits where name_hash=sha256(convert_to(uname,'UTF8'));
        update public.students set locked_until=null,failed_logins=0 where id=new.id;
        receipt := '{"pin":null,"alreadyCreated":true}';
    else
        target := cmd.response->>'status';
        update public.students set status=target where id=new.id;
        -- Admin logout requires the student's access token. Revoke all refresh
        -- sessions by user ID instead, including sessions on other devices.
        if target='locked' then delete from auth.sessions where user_id=new.id; end if;
        receipt := jsonb_build_object('status',target);
    end if;
    update public.command_log set response=receipt
        where user_id=cmd.user_id and idempotency_key=cmd.idempotency_key;
    return new;
end;
$$;
revoke execute on function app.apply_account_change() from public,anon,authenticated;
create trigger dtt_account_change before update of raw_app_meta_data on auth.users
    for each row when (new.raw_app_meta_data ? 'dtt_account_command')
    execute function app.apply_account_change();
