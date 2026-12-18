-- Teacher projections. All ownership checks use the authenticated subject.
create function app.require_teacher(cid uuid default null) returns uuid
language plpgsql stable set search_path = '' as $$
declare u uuid:=auth.uid();
begin
    if not exists(select from public.teachers where id=u) or
       (cid is not null and not exists(select from public.classes where id=cid and teacher_id=u and archived_at is null))
    then perform app.reject('FORBIDDEN'); end if;
    return u;
end;
$$;

create function public.get_my_classes() returns jsonb language plpgsql stable security definer set search_path = '' as $$
declare u uuid:=app.require_teacher();
begin
    return coalesce((select jsonb_agg(jsonb_build_object('classId',c.id,'name',c.name,
        'studentCount',(select count(*) from public.students where class_id=c.id)) order by c.created_at desc,c.id)
        from public.classes c where c.teacher_id=u and c.archived_at is null),'[]');
end;
$$;

create function public.get_class("classId" uuid) returns jsonb language plpgsql stable security definer set search_path = '' as $$
begin
    perform app.require_teacher($1);
    return (select jsonb_build_object('classId',c.id,'name',c.name,'slug',c.slug,'regionId',r.id,
        'createdAt',c.created_at,'timezone',c.timezone,'maxStudents',16,
        'studentCount',(select count(*) from public.students where class_id=c.id))
        from public.classes c join public.regions r on r.class_id=c.id where c.id=$1);
end;
$$;

create function public.get_class_students("classId" uuid) returns jsonb language plpgsql stable security definer set search_path = '' as $$
begin
    perform app.require_teacher($1);
    return coalesce((select jsonb_agg(jsonb_build_object('studentId',s.id,'displayName',s.display_name,
        'username',s.username,'status',s.status,'online',coalesce(s.last_seen_at>=now()-interval '30 seconds',false),
        'lastSeenAt',s.last_seen_at,'islandName',i.name) order by s.region_slot)
        from public.students s left join public.islands i on i.student_id=s.id where s.class_id=$1),'[]');
end;
$$;

create function public.get_class_assignments("classId" uuid) returns jsonb language plpgsql stable security definer set search_path = '' as $$
begin
    perform app.require_teacher($1);
    return coalesce((select jsonb_agg(jsonb_build_object('assignmentId',j.id,'classId',j.class_id,
        'kind',case when j.kind='mission' then 'practice' else j.kind end,'title',j.title,'setVersionId',v.id,
        'setTitle',q.title,'versionNo',v.version_no,'dueAt',j.due_at,'createdAt',j.created_at,
        'contestId',c.id,'contestState',app.live_state(c),'studentCount',stats.total,'startedCount',stats.started,
        'submittedCount',stats.submitted,'passedCount',stats.passed) order by j.created_at desc,j.id)
        from public.assignments j join public.set_versions v on v.id=j.set_version_id
        join public.question_sets q on q.id=v.set_id left join public.contests c on c.assignment_id=j.id
        cross join lateral (
            select count(distinct s.id) total,count(distinct a.student_id) started,
                count(distinct a.student_id) filter(where a.state in ('completed','locked')) submitted,
                count(distinct a.student_id) filter(where a.learning_passed) passed
            from public.students s left join public.attempts a on a.student_id=s.id and a.assignment_id=j.id
                and a.mode=j.kind where s.class_id=j.class_id
        ) stats where j.class_id=$1 and j.archived_at is null),'[]');
end;
$$;

create function public.get_contest("contestId" uuid) returns jsonb language plpgsql stable security definer set search_path = '' as $$
declare result jsonb;
begin
    select jsonb_build_object('contestId',c.id,'assignmentId',j.id,'classId',j.class_id,'title',j.title,
        'state',app.live_state(c),'durationMinutes',c.duration_minutes,'openedAt',c.opened_at,
        'closesAt',c.closes_at,'closedAt',c.closed_at,'serverNow',now(),'counts',(
            select jsonb_build_object('notStarted',count(*) filter(where a.id is null),
                'inProgress',count(*) filter(where a.state='active' and app.live_state(c)='open'),
                'submitted',count(a.id) filter(where a.state<>'active' or app.live_state(c)<>'open'))
            from public.students s left join public.attempts a on a.assignment_id=j.id and a.student_id=s.id
                and a.mode='contest' where s.class_id=j.class_id))
    into result from public.contests c join public.assignments j on j.id=c.assignment_id
    join public.classes t on t.id=j.class_id where c.id=$1 and t.teacher_id=auth.uid()
        and t.archived_at is null and j.archived_at is null;
    if not found then perform app.reject('FORBIDDEN'); end if;
    return result;
end;
$$;

create function public.get_class_rewards("classId" uuid) returns jsonb language plpgsql stable security definer set search_path = '' as $$
begin
    perform app.require_teacher($1);
    return coalesce((select jsonb_agg(jsonb_strip_nulls(jsonb_build_object('studentId',s.id,'displayName',s.display_name,
        'source',e.kind,'amount',e.delta,'at',e.created_at,'medal',b.tier,'rank',h.rank,'contestTitle',j.title))
        order by e.created_at desc,e.id desc)
        from public.students s join public.ledger_entries e on e.user_id=s.id
        left join public.contest_rank_claims h on h.ledger_entry_id=e.id and h.student_id=s.id
        left join public.badges b on b.student_id=s.id and b.contest_id=h.contest_id
        left join public.contests c on c.id=h.contest_id left join public.assignments j on j.id=c.assignment_id and j.class_id=$1
        where s.class_id=$1 and e.delta>0 and e.kind in ('learning_first','combat_first','practice','contest_rank','regrade_bonus')),'[]');
end;
$$;

alter table public.set_versions add column synthetic boolean not null default false;

create function public.get_sets() returns jsonb language plpgsql stable security definer set search_path = '' as $$
declare u uuid:=app.require_teacher();
begin
    return coalesce((select jsonb_agg(jsonb_build_object('setId',q.id,'code',q.code,'title',q.title,
        'versions',(select jsonb_agg(jsonb_strip_nulls(jsonb_build_object('setVersionId',v.id,'versionNo',v.version_no,
            'importedAt',v.imported_at,'code',q.code,'synthetic',v.synthetic or v.approved_by='synthetic-dev',
            'approvedBy',case when not v.synthetic and v.approved_by<>'synthetic-dev' then v.approved_by end,
            'requirementCount',(select count(*) from public.requirements where set_version_id=v.id),
            'questionCount',(select count(*) from public.question_versions x join public.requirements r on r.id=x.requirement_id
                where r.set_version_id=v.id))) order by v.version_no desc)
            from public.set_versions v where v.set_id=q.id)) order by q.created_at desc,q.id)
        from public.question_sets q where q.created_by=u),'[]');
end;
$$;

create function public.report_assignment("assignmentId" uuid) returns jsonb language plpgsql stable security definer set search_path = '' as $$
declare j public.assignments;
begin
    select * into j from public.assignments where id=$1 and archived_at is null;
    if not found then perform app.reject('FORBIDDEN'); end if;
    perform app.require_teacher(j.class_id);
    return (with roster as (
        select s.id,s.display_name,s.region_slot,count(a.id) attempts,
            coalesce(bool_or(a.learning_passed),false) passed,coalesce(bool_or(a.combat_outcome='won'),false) won
        from public.students s left join public.attempts a on a.student_id=s.id and a.assignment_id=j.id and a.mode=j.kind
        where s.class_id=j.class_id group by s.id
    ), outcomes as (
        select s.id,r.code,r.ord,coalesce((
            select case coalesce(x.regrade_outcome,x.outcome) when 'first_try' then 'firstTry'
                when 'after_retry' then 'afterRetry' else 'notMet' end
            from public.requirement_results x join public.attempts a on a.id=x.attempt_id
            where a.assignment_id=j.id and a.mode=j.kind and a.student_id=s.id and x.requirement_id=r.id
            order by a.started_at desc,a.id desc limit 1),'notAttempted') outcome
        from roster s cross join public.requirements r where r.set_version_id=j.set_version_id
    ), totals as (
        select r.code,r.title,r.ord,count(*) filter(where o.outcome='notAttempted') skipped,
            count(*) filter(where o.outcome<>'notAttempted') n,
            count(*) filter(where o.outcome='firstTry') first_n,count(*) filter(where o.outcome='afterRetry') retry_n,
            count(*) filter(where o.outcome='notMet') failed_n
        from public.requirements r left join outcomes o on o.code=r.code where r.set_version_id=j.set_version_id group by r.id
    )
    select jsonb_build_object('notAttemptedCount',(select count(*) from roster where attempts=0),
        'students',coalesce((select jsonb_agg(jsonb_build_object('studentId',s.id,'displayName',s.display_name,
            'attempts',s.attempts,'learningPassed',s.passed,'combatWon',s.won,'requirements',
            coalesce((select jsonb_agg(jsonb_build_object('code',code,'outcome',outcome) order by ord)
                from outcomes o where o.id=s.id),'[]')) order by region_slot) from roster s),'[]'),
        'requirements',coalesce((select jsonb_agg(jsonb_build_object('code',code,'title',title,'notAttemptedCount',skipped,
            'firstTryPct',coalesce(round(100.0*first_n/nullif(n,0)),0),
            'afterRetryPct',coalesce(round(100.0*retry_n/nullif(n,0)),0),
            'notMetPct',coalesce(round(100.0*failed_n/nullif(n,0)),0)) order by ord) from totals),'[]')));
end;
$$;

-- Called only after validation in content-import. The digest matches seed-dev.
create function app.import_version(u uuid,f jsonb,digest text) returns jsonb
language plpgsql set search_path = '' as $$
declare
    qs public.question_sets; v public.set_versions; req jsonb; q jsonb; rid uuid; qid uuid;
    variant int; is_new boolean; demo boolean:=f->>'status'='synthetic';
begin
    if not coalesce(demo or (f->>'status'='approved' and f#>>'{approval,approvedBy}' is not null
        and f#>>'{approval,approvedAt}' is not null),false) then perform app.reject('NOT_APPROVED'); end if;
    insert into public.question_sets(code,title,subject,grade,reward_scope_id,created_by)
        values(f->>'code',f->>'title',f->>'subject',(f->>'grade')::int,f->>'rewardScopeId',u)
        on conflict do nothing;
    select * into qs from public.question_sets where code=f->>'code' for update;
    if not found then perform app.reject('VERSION_CONFLICT'); end if;
    if qs.created_by<>u then perform app.reject('FORBIDDEN'); end if;
    if qs.reward_scope_id<>f->>'rewardScopeId' then perform app.reject('VERSION_CONFLICT'); end if;
    select * into v from public.set_versions where set_id=qs.id and version_no=(f->>'version')::int;
    is_new:=not found;
    if not is_new then
        if v.content_hash<>digest then perform app.reject('VERSION_CONFLICT'); end if;
    else
        insert into public.set_versions(set_id,version_no,content_hash,pass_threshold,mandatory_requirement_ids,
            wave_group_sizes,synthetic,approved_by,approved_at,imported_by)
        values(qs.id,(f->>'version')::int,digest,(f->>'passThreshold')::int,
            array(select jsonb_array_elements_text(f->'mandatoryRequirementCodes')),
            array(select jsonb_array_elements_text(f->'waveGroupSizes')::int),demo,
            case when demo then 'synthetic' else f#>>'{approval,approvedBy}' end,
            case when demo then now() else (f#>>'{approval,approvedAt}')::timestamptz end,u) returning * into v;
        for req in select jsonb_array_elements(f->'requirements') loop
            insert into public.requirements(set_version_id,code,title,wave_group,ord,is_mandatory)
            values(v.id,req->>'code',req->>'title',(req->>'waveGroup')::int,(req->>'order')::int,
                (f->'mandatoryRequirementCodes') ? (req->>'code')) returning id into rid;
            variant:=0;
            for q in select jsonb_array_elements(req->'questions') loop
                if q->>'role'='variant' then variant:=variant+1; end if;
                insert into public.question_versions(requirement_id,code,role,variant_ord,kind,prompt,
                    code_block,options,explanation)
                values(rid,q->>'code',q->>'role',case when q->>'role'='original' then 0 else variant end,
                    q->>'kind',q->>'prompt',q->>'codeBlock',q->'options',q->>'explanation') returning id into qid;
                insert into public.question_keys(question_version_id,answer,answer_display)
                values(qid,q-array['code','role','kind','prompt','codeBlock','options','explanation','answerDisplay'],
                    coalesce(q->>'answerDisplay',case q->>'kind'
                        when 'trueFalse' then case when (q->>'correctAnswer')::boolean then 'Đúng' else 'Sai' end
                        when 'singleChoice' then (select x->>'text' from jsonb_array_elements(q->'options') x
                            where x->>'id'=q->>'correctOptionId')
                        else q#>>'{acceptedAnswers,0}' end));
            end loop;
        end loop;
    end if;
    return jsonb_build_object('setId',qs.id,'setVersionId',v.id,'versionNo',v.version_no,'created',is_new,
        'warnings',case when demo then '["SYNTHETIC_SET"]'::jsonb else '[]'::jsonb end);
end;
$$;

create function app.teacher_write(u uuid,op text,p jsonb) returns jsonb language plpgsql set search_path = '' as $$
declare
    k uuid; digest text; prior public.command_log; result jsonb; cid uuid; rid uuid; aid uuid; contest uuid;
    label text:=btrim(p->>'name'); tz text:=coalesce(p->>'timezone','Asia/Ho_Chi_Minh'); slug_value text;
    duration int; vid uuid;
begin
    perform from public.teachers where id=u for update;
    if not found then perform app.reject('FORBIDDEN'); end if;
    if op='create_assignment' then
        cid:=(p->>'classId')::uuid;
        if cid is null then perform app.reject('VALIDATION_FAILED'); end if;
        perform app.require_teacher(cid);
    end if;
    if coalesce(p->>'idempotencyKey','') !~* '^[a-f0-9]{8}-[a-f0-9]{4}-4[a-f0-9]{3}-[89ab][a-f0-9]{3}-[a-f0-9]{12}$'
        then perform app.reject('VALIDATION_FAILED'); end if;
    k:=(p->>'idempotencyKey')::uuid;
    digest:=encode(sha256(convert_to(p::text,'UTF8')),'hex');
    select * into prior from public.command_log where user_id=u and idempotency_key=k;
    if found then
        if prior.endpoint<>op or prior.request_hash<>digest then perform app.reject('IDEMPOTENCY_MISMATCH'); end if;
        return prior.response;
    end if;
    if op='create_class' then
        if coalesce(label,'')='' or not exists(select from pg_catalog.pg_timezone_names where name=tz)
            then perform app.reject('VALIDATION_FAILED'); end if;
        slug_value:='lop-'||left(gen_random_uuid()::text,8);
        insert into public.classes(teacher_id,name,slug,timezone) values(u,label,slug_value,tz) returning id into cid;
        insert into public.regions(class_id,name) values(cid,label) returning id into rid;
        result:=jsonb_build_object('classId',cid,'regionId',rid,'slug',slug_value);
    elsif op='create_assignment' then
        vid:=(p->>'setVersionId')::uuid;
        if not exists(select from public.set_versions v join public.question_sets q on q.id=v.set_id
            where v.id=vid and q.created_by=u) then perform app.reject('FORBIDDEN'); end if;
        if coalesce(p->>'kind','') not in ('practice','contest') or coalesce(btrim(p->>'title'),'')=''
            then perform app.reject('VALIDATION_FAILED'); end if;
        insert into public.assignments(class_id,set_version_id,kind,title,due_at,created_by)
        values(cid,vid,case when p->>'kind'='contest' then 'contest' else 'mission' end,btrim(p->>'title'),
            case when p->>'kind'='practice' then (p->>'dueAt')::timestamptz end,u) returning id into aid;
        if p->>'kind'='contest' then
            duration:=(p->>'contestDurationMinutes')::int;
            if duration is null or duration not between 5 and 45 then perform app.reject('INVALID_DURATION'); end if;
            insert into public.contests(assignment_id,state,duration_minutes) values(aid,'scheduled',duration) returning id into contest;
        end if;
        result:=jsonb_strip_nulls(jsonb_build_object('assignmentId',aid,'contestId',contest));
    elsif op='content-import' then
        result:=app.import_version(u,p->'file',p->>'digest');
    else perform app.reject('FORBIDDEN');
    end if;
    insert into public.command_log(user_id,idempotency_key,endpoint,request_hash,response) values(u,k,op,digest,result);
    return result;
exception when invalid_text_representation or invalid_datetime_format or datetime_field_overflow or numeric_value_out_of_range
    then perform app.reject('VALIDATION_FAILED');
end;
$$;

create function public.create_class(p jsonb) returns jsonb language sql security definer set search_path = '' as $$
    select app.teacher_write(auth.uid(),'create_class',p)
$$;
create function public.create_assignment(p jsonb) returns jsonb language sql security definer set search_path = '' as $$
    select app.teacher_write(auth.uid(),'create_assignment',p)
$$;
create function public.teacher_import(p_user uuid,p jsonb) returns jsonb language sql security definer set search_path = '' as $$
    select app.teacher_write(p_user,'content-import',p)
$$;

revoke execute on function app.require_teacher(uuid),app.import_version(uuid,jsonb,text),app.teacher_write(uuid,text,jsonb),
    public.teacher_import(uuid,jsonb) from public,anon,authenticated;
grant execute on function public.teacher_import(uuid,jsonb) to service_role;
revoke execute on function public.get_my_classes(),public.get_class(uuid),public.get_class_students(uuid),
    public.get_class_assignments(uuid),public.get_class_rewards(uuid),public.get_contest(uuid),public.get_sets(),
    public.report_assignment(uuid),public.create_class(jsonb),public.create_assignment(jsonb) from public,anon,authenticated;
grant execute on function public.get_my_classes(),public.get_class(uuid),public.get_class_students(uuid),
    public.get_class_assignments(uuid),public.get_class_rewards(uuid),public.get_contest(uuid),public.get_sets(),
    public.report_assignment(uuid),public.create_class(jsonb),public.create_assignment(jsonb) to authenticated;
