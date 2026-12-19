-- Single statement: a failed assertion or FK check rolls back the whole seed.
do $seed$
declare
    data jsonb := $input$__PAYLOAD__$input$;
    demo jsonb := data->'demo';
    cid constant uuid := 'bc9d1407-d27c-4eab-a52f-8b8ed066a439';
    tid constant uuid := '7767cb7d-a731-4c78-90de-d4e369bed439';
    slug_demo constant text := 'dtt-demo-8a1';
    class_name constant text := 'Lớp 8A1';
    members uuid[];
    runs uuid[];
    uid_demo uuid;
    land uuid;
    set_id_demo uuid;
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
    pupil jsonb;
    cfg jsonb;
    prior uuid;
    prior_run uuid;
    hp int := (data#>>'{combat,baseHp}')::int;
    previous_end timestamptz := now()-interval '1 day';
begin
    perform pg_advisory_xact_lock(hashtext('dtt-demo-8a1'));
    select value into strict cfg from public.app_config where key='island.catalog';
    if cfg->'catalog' is distinct from data->'catalog' or cfg->'landings' is null
    then raise exception 'Check island migrations'; end if;
    perform 1 from public.classes where id=cid and slug=slug_demo and teacher_id=tid for update;
    existing := found;
    if existing then
        select array_agg(s.id) into members from public.students s join auth.users u on u.id=s.id
        where s.class_id=cid and data->'pins' ? s.username
            and u.email=s.username||'@'||slug_demo||'.dtt.invalid'
            and u.raw_app_meta_data->>'demo_class'=cid::text;
        if cardinality(members) is distinct from 12
            or (select count(*) from public.students where class_id=cid)<>12
            or not exists (select from auth.users where id=tid and email='teacher@dtt-demo-8a1.dtt.invalid' and raw_app_meta_data->>'demo_class'=cid::text)
        then raise exception 'Unexpected demo roster'; end if;

        if not (data->>'reset')::boolean then
            if exists (select from public.students s join auth.users u on s.id=u.id
                where s.class_id=cid and u.encrypted_password is distinct from
                    extensions.crypt((data->'pins'->>s.username)||(data->>'pepper'),u.encrypted_password))
            then raise exception 'Local PIN mismatch'; end if;
            if not exists (select from auth.users where id=tid and encrypted_password=
                extensions.crypt(data->>'teacher',encrypted_password))
            then raise exception 'Teacher password mismatch'; end if;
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

    for slot in 0..12 loop
        pupil := data->'roster'->(slot-1);
        nick := case when slot=0 then 'teacher' else pupil->>'username' end;
        mail := nick||'@'||slug_demo||'.dtt.invalid';
        uid_demo := case when slot=0 then tid else gen_random_uuid() end;
        pwd := case when slot=0 then data->>'teacher'
                    else (data->'pins'->>nick)||(data->>'pepper') end;
        if slot=0 and existing then
            if exists (select from public.classes where teacher_id=tid)
            then raise exception 'Shared teacher'; end if;
            delete from auth.sessions where user_id=tid;
            delete from public.command_log where user_id=tid;
            update public.teachers set display_name='Cô Nguyễn Thu Hà' where id=tid;
            update auth.users set encrypted_password=extensions.crypt(pwd,extensions.gen_salt('bf')),
                updated_at=now() where id=tid;
        else
            insert into auth.users(instance_id,id,aud,role,email,encrypted_password,email_confirmed_at,
                raw_app_meta_data,raw_user_meta_data,created_at,updated_at,confirmation_token,recovery_token,
                email_change_token_new,email_change,email_change_token_current,reauthentication_token)
            values ('00000000-0000-0000-0000-000000000000',uid_demo,'authenticated','authenticated',mail,
                extensions.crypt(pwd,extensions.gen_salt('bf')),now(),
                jsonb_build_object('provider','email','providers',array['email'],'demo_class',cid),
                '{"email_verified":true}',now(),now(),'','','','','','');
            insert into auth.identities(id,user_id,provider_id,identity_data,provider,created_at,updated_at)
            values (gen_random_uuid(),uid_demo,uid_demo::text,
                jsonb_build_object('sub',uid_demo,'email',mail,'email_verified',true,'phone_verified',false),
                'email',now(),now());
        end if;
        if slot=0 then
            if not existing then
                insert into public.teachers(id,display_name) values(tid,'Cô Nguyễn Thu Hà');
            end if;
            insert into public.classes(id,teacher_id,name,slug) values(cid,tid,class_name,slug_demo);
            insert into public.regions(class_id,name) values(cid,class_name);
        else
            insert into public.students(id,class_id,username,display_name,region_slot)
                values(uid_demo,cid,nick,pupil->>'name',slot);
            insert into public.wallets(student_id,balance) values(uid_demo,(pupil->>'balance')::int);
            insert into public.ledger_entries(user_id,delta,balance_after,kind,ref,idempotency_key)
                values(uid_demo,(pupil->>'balance')::int,(pupil->>'balance')::int,'adjustment',
                       '{"source":"demo"}',gen_random_uuid());
            insert into public.islands(student_id,name,name_set_at) values(uid_demo,pupil->>'island',now()) returning id into land;
            insert into public.buildings(island_id,type,level,cell_x,cell_y,rotation,invested,is_starting)
                select land,b->>'type',(b->>'level')::int,(b#>>'{cell,0}')::int,(b#>>'{cell,1}')::int,
                    (b->>'rotation')::int,(b->>'invested')::int,(b->>'starting')::boolean
                from jsonb_array_elements(pupil->'buildings') b;
            -- Only the fixed starting hall overlaps the end of the path.
            perform app.check_layout(land,cfg,array(select id from public.buildings
                where island_id=land and type<>'town_hall'),0);
        end if;
    end loop;

    -- Published content is immutable and may also be referenced by other classes.
    select id into set_id_demo from public.question_sets where code=demo->>'code' and created_by=tid;
    if not found then
        insert into public.question_sets(code,title,subject,grade,reward_scope_id,created_by)
            values(demo->>'code',demo->>'title',demo->>'subject',(demo->>'grade')::int,
                   demo->>'rewardScopeId',tid) returning id into set_id_demo;
    end if;
    select id into version_id from public.set_versions where set_id=set_id_demo
        and version_no=(demo->>'version')::int and content_hash=data->>'digest';
    if not found then
        insert into public.set_versions(set_id,version_no,content_hash,pass_threshold,mandatory_requirement_ids,
            wave_group_sizes,approved_by,approved_at,imported_by)
        values(set_id_demo,(demo->>'version')::int,data->>'digest',(demo->>'passThreshold')::int,
            array(select jsonb_array_elements_text(demo->'mandatoryRequirementCodes')),
            array(select jsonb_array_elements_text(demo->'waveGroupSizes')::int),
            'synthetic-demo',now(),tid) returning id into version_id;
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
    insert into public.assignments(class_id,set_version_id,kind,title,created_by,due_at)
        values(cid,version_id,'mission',demo->>'title',tid,now()+interval '7 days');
    insert into public.assignments(class_id,set_version_id,kind,title,created_by)
        values(cid,version_id,'contest','Thử thách Python 8A1',tid) returning id into job;
    insert into public.contests(assignment_id,state,duration_minutes) values(job,'scheduled',15);

    -- Historical scores only. Settle through the normal ranking and badge function.
    insert into public.assignments(class_id,set_version_id,kind,title,created_by,created_at,archived_at)
        values(cid,version_id,'contest','Khởi động tuần trước',tid,previous_end-interval '1 day',now())
        returning id into job;
    insert into public.contests(assignment_id,state,duration_minutes,opened_at,closes_at,closed_at,closed_reason)
        values(job,'closed',15,previous_end-interval '15 minutes',previous_end,previous_end,'timeout')
        returning id into prior;
    for place in 1..3 loop
        select id into strict uid_demo from public.students where class_id=cid and region_slot=place+2;
        insert into public.attempts(student_id,assignment_id,mode,state,phase,current_wave,seed,
            config_version,layout_id,config_snapshot,buildings_snapshot,structures_snapshot,
            workshop_level,workshop_pct,starting_reinforcement,reinforcement,
            starting_town_hall_hp,base_hp,combat_outcome,learning_passed,started_at,ended_at)
        values(uid_demo,job,'contest','completed','result',3,place,data#>>'{combat,configVersion}',
            'standard',data->'combat','[]','[]',0,0,(data#>>'{combat,reinforcement,initial}')::int,
            0,hp,hp-place*6,'won',true,previous_end-interval '14 minutes',previous_end-interval '1 minute')
        returning id into prior_run;
        insert into public.requirement_results(attempt_id,requirement_id,outcome,reinforcement_granted,decided_at)
            select prior_run,id,case when ord<=9-place then 'first_try' else 'not_met' end,
                case when ord<=9-place then (data#>>'{combat,reinforcement,perRequirementMet}')::int else 0 end,
                previous_end-interval '2 minutes'
            from public.requirements where set_version_id=version_id;
    end loop;
    perform app.finalize_contest(prior,false);
end;
$seed$;
