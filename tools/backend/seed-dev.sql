-- Single statement: a failed assertion or FK check rolls back the whole seed.
do $seed$
declare
    data jsonb := $input$__PAYLOAD__$input$;
    demo jsonb := data->'demo';
    cid constant uuid := 'a1338505-6df8-4b46-b417-ab88787a305d';
    tid constant uuid := '81cc4a66-8aaf-45a3-88fc-a141decb305d';
    slug_dev constant text := 'dtt-dev-8a';
    class_name constant text := 'Lớp Thử 8A';
    members uuid[];
    runs uuid[];
    uid_dev uuid;
    land uuid;
    set_id_dev uuid;
    version_id uuid;
    rid uuid;
    qid uuid;
    job uuid;
    req jsonb;
    q jsonb;
    variant int;
    nick text;
    mail text;
    pwd text;
    existing boolean;
begin
    perform pg_advisory_xact_lock(hashtext('dtt-dev-8a'));
    perform 1 from public.classes where id=cid and slug=slug_dev and teacher_id=tid for update;
    existing := found;
    if existing then
        select array_agg(s.id) into members from public.students s join auth.users u on u.id=s.id
        where s.class_id=cid and data->'pins' ? s.username
            and u.email=s.username||'@'||slug_dev||'.dtt.invalid'
            and u.raw_app_meta_data->>'dev_class'=cid::text;
        if cardinality(members) is distinct from 6
            or (select count(*) from public.students where class_id=cid)<>6
            or not exists (select from auth.users where id=tid and raw_app_meta_data->>'dev_class'=cid::text)
        then raise exception 'Unexpected dev roster'; end if;

        if not (data->>'reset')::boolean then
            if exists (select from public.students s join auth.users u on s.id=u.id
                where s.class_id=cid and u.encrypted_password is distinct from
                    extensions.crypt((data->'pins'->>s.username)||(data->>'pepper'),u.encrypted_password))
            then raise exception 'Local PIN mismatch'; end if;
            return;
        end if;

        select array_agg(id) into runs from public.attempts where student_id=any(members);
        delete from public.combat_commands where attempt_id=any(runs);
        delete from public.wave_checkpoints where attempt_id=any(runs);
        delete from public.wave_deployments where attempt_id=any(runs);
        delete from public.answer_submissions where attempt_id=any(runs);
        delete from public.attempt_questions where attempt_id=any(runs);
        delete from public.requirement_results where attempt_id=any(runs);
        delete from public.reward_claims where student_id=any(members);
        delete from public.practice_claims where student_id=any(members);
        delete from public.contest_rank_claims where student_id=any(members);
        delete from public.badges where student_id=any(members);
        delete from public.attempts where student_id=any(members);
        delete from public.contests where assignment_id in (select id from public.assignments where class_id=cid);
        delete from public.assignments where class_id=cid;
        delete from public.ledger_entries where user_id=any(members);
        delete from public.wallets where student_id=any(members);
        delete from public.buildings where island_id in (select id from public.islands where student_id=any(members));
        delete from public.islands where student_id=any(members);
        delete from public.activity_events where class_id=cid;
        delete from public.audit_log where class_id=cid;
        delete from public.pilot_events where student_id=any(members);
        delete from public.client_errors where user_id=any(members);
        delete from public.command_log where user_id=any(members);
        delete from app.login_limits where name_hash in
            (select sha256(convert_to(username,'UTF8')) from public.students where class_id=cid);
        delete from public.students where class_id=cid;
        delete from auth.identities where user_id=any(members);
        delete from auth.users where id=any(members);
        delete from public.regions where class_id=cid;
        delete from public.classes where id=cid;
    end if;

    for slot in 0..6 loop
        nick := case when slot=0 then 'teacher' else 'hs0'||slot end;
        mail := nick||'@'||slug_dev||'.dtt.invalid';
        uid_dev := case when slot=0 then tid else gen_random_uuid() end;
        pwd := case when slot=0 then data->>'teacher'
                    else (data->'pins'->>nick)||(data->>'pepper') end;
        if slot=0 and existing then
            if exists (select from public.classes where teacher_id=tid)
            then raise exception 'Shared teacher'; end if;
            update auth.users set encrypted_password=extensions.crypt(pwd,extensions.gen_salt('bf')),
                updated_at=now() where id=tid;
        else
            insert into auth.users(instance_id,id,aud,role,email,encrypted_password,email_confirmed_at,
                raw_app_meta_data,raw_user_meta_data,created_at,updated_at,confirmation_token,recovery_token,
                email_change_token_new,email_change,email_change_token_current,reauthentication_token)
            values ('00000000-0000-0000-0000-000000000000',uid_dev,'authenticated','authenticated',mail,
                extensions.crypt(pwd,extensions.gen_salt('bf')),now(),
                jsonb_build_object('provider','email','providers',array['email'],'dev_class',cid),
                '{"email_verified":true}',now(),now(),'','','','','','');
            insert into auth.identities(id,user_id,provider_id,identity_data,provider,created_at,updated_at)
            values (gen_random_uuid(),uid_dev,uid_dev::text,
                jsonb_build_object('sub',uid_dev,'email',mail,'email_verified',true,'phone_verified',false),
                'email',now(),now());
        end if;
        if slot=0 then
            if not existing then
                insert into public.teachers(id,display_name) values(tid,'Giáo viên thử');
            end if;
            insert into public.classes(id,teacher_id,name,slug) values(cid,tid,class_name,slug_dev);
            insert into public.regions(class_id,name) values(cid,class_name);
        else
            insert into public.students(id,class_id,username,display_name,region_slot)
                values(uid_dev,cid,nick,'Học sinh 0'||slot,slot);
            insert into public.wallets(student_id,balance) values(uid_dev,(data->>'balance')::int);
            insert into public.islands(student_id) values(uid_dev) returning id into land;
            insert into public.buildings(island_id,type,level,cell_x,cell_y,rotation,invested,is_starting)
                select land,b->>'type',(b->>'level')::int,(b#>>'{cell,0}')::int,(b#>>'{cell,1}')::int,
                    (b->>'rotation')::int,0,true from jsonb_array_elements(data->'buildings') b;
        end if;
    end loop;

    -- Published content is immutable and may also be referenced by other classes.
    select id into set_id_dev from public.question_sets where code=demo->>'code' and created_by=tid;
    if not found then
        insert into public.question_sets(code,title,subject,grade,reward_scope_id,created_by)
            values(demo->>'code',demo->>'title',demo->>'subject',(demo->>'grade')::int,
                   demo->>'rewardScopeId',tid) returning id into set_id_dev;
    end if;
    select id into version_id from public.set_versions where set_id=set_id_dev
        and version_no=(demo->>'version')::int and content_hash=data->>'digest';
    if not found then
        insert into public.set_versions(set_id,version_no,content_hash,pass_threshold,mandatory_requirement_ids,
            wave_group_sizes,approved_by,approved_at,imported_by)
        values(set_id_dev,(demo->>'version')::int,data->>'digest',(demo->>'passThreshold')::int,
            array(select jsonb_array_elements_text(demo->'mandatoryRequirementCodes')),
            array(select jsonb_array_elements_text(demo->'waveGroupSizes')::int),
            'synthetic-dev',now(),tid) returning id into version_id;
        for req in select jsonb_array_elements(demo->'requirements') loop
            insert into public.requirements(set_version_id,code,title,wave_group,ord,is_mandatory)
            values(version_id,req->>'code',req->>'title',(req->>'waveGroup')::int,(req->>'order')::int,
                (demo->'mandatoryRequirementCodes') ? (req->>'code')) returning id into rid;
            variant := 0;
            for q in select jsonb_array_elements(req->'questions') loop
                if q->>'role'='variant' then variant := variant+1; end if;
                insert into public.question_versions(requirement_id,code,role,variant_ord,kind,prompt,
                    code_block,options,explanation)
                values(rid,q->>'code',q->>'role',case when q->>'role'='original' then 0 else variant end,
                    q->>'kind',q->>'prompt',q->>'codeBlock',q->'options',q->>'explanation') returning id into qid;
                insert into public.question_keys(question_version_id,answer,answer_display)
                values(qid,q - array['code','role','kind','prompt','codeBlock','options','explanation','answerDisplay'],
                    q->>'answerDisplay');
            end loop;
        end loop;
    end if;
    insert into public.assignments(class_id,set_version_id,kind,title,created_by)
        values(cid,version_id,'mission',demo->>'title',tid);
    insert into public.assignments(class_id,set_version_id,kind,title,created_by)
        values(cid,version_id,'contest','Thi thử Toán tử Python',tid) returning id into job;
    -- Dev-only window. The normal teacher duration field is constrained to 5..45.
    insert into public.contests(assignment_id,state,duration_minutes,opened_at,closes_at)
        values(job,'open',(data->>'duration')::int,now(),now()+interval '2 hours');
end;
$seed$;
