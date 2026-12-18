-- Serialize password checks per normalized username, including unknown users.
create table app.login_limits (
    name_hash bytea primary key,
    window_start timestamptz not null default now(),
    requests int not null default 0,
    failures int not null default 0,
    locked_until timestamptz,
    lease uuid,
    lease_until timestamptz
);
alter table app.login_limits enable row level security;
revoke all on app.login_limits from public,anon,authenticated;
create policy server_only on app.login_limits for all to service_role using (true) with check (true);

create function public.game_login(p_name text,p_lease uuid default null,p_success boolean default null)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
    h bytea:=sha256(convert_to(p_name,'UTF8'));
    lim app.login_limits;
    s public.students;
    threshold int:=coalesce((select (value#>>'{}')::int from public.app_config where key='login_max_failures'),5);
    profile jsonb;
begin
    if p_lease is null then
        delete from app.login_limits where window_start<now()-interval '1 day' and coalesce(lease_until,now())<=now();
        insert into app.login_limits(name_hash) values(h) on conflict do nothing;
    end if;
    select * into lim from app.login_limits where name_hash=h for update;
    if not found then return '{"error":"INVALID_CREDENTIALS"}'; end if;
    select * into s from public.students where username=p_name for update;
    if p_lease is null then
        if lim.window_start<=now()-interval '1 minute' then lim.requests:=0;lim.window_start:=now();end if;
        if lim.requests>=15 or lim.lease_until>now() then
            return jsonb_build_object('error','RATE_LIMITED','retryAfterSeconds',
                case when lim.requests>=15 then ceil(extract(epoch from lim.window_start+interval '1 minute'-now())) else 1 end);
        end if;
        lim.locked_until:=greatest(lim.locked_until,s.locked_until);
        if lim.locked_until>now() then
            return jsonb_build_object('error','ACCOUNT_LOCKED','retryAfterSeconds',ceil(extract(epoch from lim.locked_until-now())));
        end if;
        if lim.locked_until is not null then lim.failures:=0; else lim.failures:=coalesce(s.failed_logins,lim.failures);end if;
        lim.lease:=gen_random_uuid();
        update app.login_limits set lease=lim.lease,lease_until=now()+interval '30 seconds',failures=lim.failures,
            locked_until=null,window_start=lim.window_start,requests=lim.requests+1 where name_hash=h;
        select jsonb_build_object('id',s.id,'displayName',s.display_name,'classId',s.class_id,
            'regionId',r.id,'islandId',i.id,'email',s.username||'@'||c.slug||'.dtt.invalid') into profile
            from public.classes c join public.regions r on r.class_id=c.id join public.islands i on i.student_id=s.id
            where c.id=s.class_id and c.archived_at is null and s.status='active';
        return jsonb_build_object('lease',lim.lease,'profile',profile);
    end if;
    if lim.lease is distinct from p_lease or lim.lease_until<=now() then return '{"error":"INVALID_CREDENTIALS"}'; end if;
    if p_success is true and s.status is distinct from 'active' then p_success:=false; end if;
    lim.failures:=case when p_success then 0 when p_success is false then lim.failures+1 else lim.failures end;
    lim.locked_until:=case when lim.failures>=threshold then now()+interval '5 minutes' end;
    update app.login_limits set lease=null,lease_until=null,failures=lim.failures,locked_until=lim.locked_until where name_hash=h;
    update public.students set failed_logins=lim.failures,locked_until=lim.locked_until where id=s.id;
    if lim.locked_until is not null then return '{"error":"ACCOUNT_LOCKED","retryAfterSeconds":300}'; end if;
    if p_success is false then return '{"error":"INVALID_CREDENTIALS"}'; end if;
    return jsonb_build_object('serverTime',now());
end;
$$;
revoke execute on function public.game_login(text,uuid,boolean) from public,anon,authenticated;
grant execute on function public.game_login(text,uuid,boolean) to service_role;
