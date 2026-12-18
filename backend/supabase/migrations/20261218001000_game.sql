-- Private projection for reconnect and optimistic concurrency. T-301 grants
-- authenticated users only an explicit subset of the attempts columns.
alter table public.attempts add column game jsonb,
    add column last_write timestamptz not null default now();

-- Read under the same locks on prepare and commit. No answer key is stored
-- in the projection, command log or any client-visible snapshot.
create function app.game_context(p_user uuid,p_endpoint text,p jsonb)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
    s public.students;
    a public.attempts;
    job public.assignments;
    ct public.contests;
    v public.set_versions;
    land public.islands;
    scope text;
    day_key date;
    ctx jsonb;
    funds int;
    qid uuid;
begin
    select * into s from public.students where id=p_user and status='active' for update;
    if not found then return jsonb_build_object('error','FORBIDDEN'); end if;
    select (now() at time zone timezone)::date into day_key from public.classes
        where id=s.class_id and archived_at is null for share;
    if not found then return jsonb_build_object('error','FORBIDDEN'); end if;
    if p_endpoint='attempt-start' then
        select * into job from public.assignments where id=(p->>'assignmentId')::uuid
            and class_id=s.class_id and archived_at is null for share;
        if not found then return jsonb_build_object('error','ASSIGNMENT_NOT_AVAILABLE'); end if;
    else
        select j.* into job from public.assignments j join public.attempts t on t.assignment_id=j.id
            where t.id=(p->>'attemptId')::uuid and t.student_id=p_user and j.class_id=s.class_id for share of j;
        if not found then return jsonb_build_object('error','NOT_FOUND'); end if;
    end if;
    select * into ct from public.contests where assignment_id=job.id for share;
    if ct.state='open' and ct.closes_at<=now() then ct.state:='closed'; end if;
    select * into a from public.attempts where assignment_id=job.id and student_id=p_user
        and case when p_endpoint='attempt-start' then state='active' else id=(p->>'attemptId')::uuid end for update;
    if a.state='active' and ((a.mode='contest' and ct.state is distinct from 'open')
        or a.last_write<=now()-interval '12 hours') then
        update public.attempts set state=case when mode='contest' then 'locked' else 'abandoned' end,
            phase='result',reinforcement=0,ended_at=now() where id=a.id returning * into a;
        if p_endpoint='attempt-start' then a:=null; end if;
    end if;
    select * into v from public.set_versions where id=job.set_version_id;
    select reward_scope_id into scope from public.question_sets where id=v.set_id;
    select balance into funds from public.wallets where student_id=p_user for update;
    if not found then return jsonb_build_object('error','INTERNAL'); end if;
    ctx:=jsonb_build_object('game',a.game,'status',a.state,'studentId',p_user,'kind',job.kind,
        'contestState',ct.state,'closesAt',ct.closes_at,'threshold',v.pass_threshold,
        'rewardScopeId',scope,'serviceDay',day_key,'balance',funds,
        'configVersion',coalesce((select value from public.app_config where key='config_version'),'"1.2.0"'),
        'first',coalesce((select jsonb_agg(jsonb_build_object('studentId',student_id,'rewardScopeId',reward_scope_id,
            'condition',condition,'attemptId',attempt_id) order by condition) from public.reward_claims
            where student_id=p_user and reward_scope_id=scope),'[]'),
        'practice',coalesce((select jsonb_agg(jsonb_build_object('studentId',student_id,'serviceDay',service_day,
            'slot',slot,'attemptId',attempt_id) order by slot,service_day) from public.practice_claims
            where student_id=p_user and (service_day=day_key or attempt_id=a.id)),'[]'));
    if p_endpoint='attempt-start' and a.id is null then
        select * into land from public.islands where student_id=p_user for update;
        ctx:=ctx||jsonb_build_object(
            'played',exists(select from public.attempts where student_id=p_user and assignment_id=job.id and mode='contest'),
            'buildings',coalesce((select jsonb_agg(jsonb_build_object('id',b.id,'type',b.type,'level',b.level,
                'cell',array[b.cell_x,b.cell_y],'rotation',b.rotation,'stored',false,'status',b.status,
                'repairCost',b.repair_cost,'paidValue',nullif(b.invested,0)) order by b.created_at,b.id)
                from public.buildings b where b.island_id=land.id and not b.stored),'[]'),
            'requirements',coalesce((select jsonb_agg(jsonb_build_object('requirementId',r.id,'title',r.title,
                'wave',r.wave_group,'mandatory',r.is_mandatory or r.code=any(v.mandatory_requirement_ids),
                'last',(select sub.question_version_id from public.answer_submissions sub
                    join public.attempts prev on prev.id=sub.attempt_id
                    join public.question_versions q on q.id=sub.question_version_id
                    where prev.student_id=p_user and sub.requirement_id=r.id and q.role='variant'
                    order by sub.submitted_at desc,sub.id desc limit 1),
                'questions',(select jsonb_agg(jsonb_build_object('questionVersionId',q.id,'role',q.role,
                    'kind',q.kind,'prompt',q.prompt,'codeBlock',q.code_block,'options',q.options) order by q.variant_ord)
                    from public.question_versions q where q.requirement_id=r.id))
                order by r.wave_group,r.ord) from public.requirements r where r.set_version_id=v.id),'[]'));
    elsif p_endpoint='answer-submit' then
        qid:=(a.game#>>'{pending,questionVersionId}')::uuid;
        ctx:=ctx||coalesce((select jsonb_build_object('key',k.answer,'display',k.answer_display,'explanation',q.explanation)
            from public.question_keys k join public.question_versions q on q.id=k.question_version_id
            where k.question_version_id=qid),'{}');
    elsif p_endpoint='attempt-finish' then
        ctx:=ctx||jsonb_build_object('scores',coalesce((select jsonb_agg((game->>'score')::int order by id)
            from public.attempts where assignment_id=job.id and mode='contest' and student_id<>p_user),'[]'));
    end if;
    return ctx;
end;
$$;
revoke execute on function app.game_context(uuid,text,jsonb) from public,anon,authenticated;
grant execute on function app.game_context(uuid,text,jsonb) to service_role;

create function app.game_reward(p_user uuid,p_key uuid,p_attempt uuid,ctx jsonb,reward jsonb)
returns void language plpgsql security definer set search_path = '' as $$
declare
    new_balance int;
    entry_id bigint;
    amount int:=(reward->>'amount')::int;
    reason text:=reward->>'kind';
    service_date date:=(ctx->>'serviceDay')::date;
begin
    if amount is null then return; end if;
    if amount<=0 or reason not in ('learning_first','combat_first','practice') then
        raise exception 'Invalid reward';
    end if;
    update public.wallets set balance=balance+amount,updated_at=now() where student_id=p_user
        returning balance into strict new_balance;
    if new_balance is distinct from (reward->>'balanceAfter')::int then raise exception 'Invalid balance'; end if;
    insert into public.ledger_entries(user_id,delta,balance_after,kind,ref,idempotency_key)
        values(p_user,amount,new_balance,reason,jsonb_build_object('attemptId',p_attempt),p_key) returning id into entry_id;
    if reason='practice' then
        insert into public.practice_claims(student_id,service_day,slot,attempt_id,ledger_entry_id)
        values(p_user,service_date,(select min(n) from generate_series(1,3) n where not exists
            (select from public.practice_claims where student_id=p_user and service_day=service_date and slot=n)),p_attempt,entry_id);
    else
        insert into public.reward_claims(student_id,reward_scope_id,condition,attempt_id,ledger_entry_id)
            values(p_user,ctx->>'rewardScopeId',split_part(reason,'_',1),p_attempt,entry_id);
    end if;
end;
$$;
revoke execute on function app.game_reward(uuid,uuid,uuid,jsonb,jsonb) from public,anon,authenticated;
grant execute on function app.game_reward(uuid,uuid,uuid,jsonb,jsonb) to service_role;

create function public.game_command(p_user uuid,p_endpoint text,p jsonb,p_version text default null,p_change jsonb default null)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
    k uuid:=(p->>'idempotencyKey')::uuid;
    digest text:=encode(sha256(convert_to(p::text,'UTF8')),'hex');
    prior public.command_log;
    ctx jsonb;
    version text;
    g jsonb:=p_change->'game';
    resp jsonb:=p_change->'response';
    aid uuid:=(g->>'attemptId')::uuid;
    b jsonb:=g->'battle';
    sub jsonb:=p_change->'submission';
    pending jsonb:=p_change->'pending';
    flags_in text[]:=array(select jsonb_array_elements_text(p_change->'flags'));
    before_hp int;
    land uuid;
    wave_no int;
begin
    if p_endpoint not in ('attempt-start','answer-submit','wave-start','wave-checkpoint','attempt-finish','get-attempt-state')
        or (k is null and p_endpoint<>'get-attempt-state') then return '{"error":"VALIDATION_FAILED"}'; end if;
    perform from public.students where id=p_user and status='active' for update;
    if not found then return '{"error":"FORBIDDEN"}'; end if;
    select * into prior from public.command_log where user_id=p_user and idempotency_key=k;
    if found then
        if prior.endpoint<>p_endpoint or prior.request_hash<>digest then return '{"error":"IDEMPOTENCY_MISMATCH"}'; end if;
        return jsonb_build_object('response',prior.response);
    end if;
    ctx:=app.game_context(p_user,p_endpoint,p);
    if ctx?'error' then return ctx; end if;
    version:=encode(sha256(convert_to(ctx::text,'UTF8')),'hex');
    if p_change is null or p_endpoint='get-attempt-state' then return jsonb_build_object('context',ctx,'version',version); end if;
    if version is distinct from p_version then return '{"error":"VERSION_CONFLICT"}'; end if;
    wave_no:=(p->>'wave')::int;
    if p_endpoint='attempt-start' then
        if ctx->>'game' is null then
            insert into public.attempts(id,student_id,assignment_id,mode,seed,config_version,layout_id,config_snapshot,
                buildings_snapshot,structures_snapshot,workshop_level,workshop_pct,starting_reinforcement,
                reinforcement,starting_town_hall_hp,base_hp,game)
            values(aid,p_user,(p->>'assignmentId')::uuid,g->>'mode',(g->>'seed')::bigint,g->>'configVersion',
                resp->>'layoutId',p_change->'config',b->'buildings',b->'structures',(b->>'workshopLevel')::int,
                (b->>'workshopPct')::int,(resp->>'reinforcement')::int,(resp->>'reinforcement')::int,
                (g->>'baseHp')::int,(g->>'baseHp')::int,g||jsonb_build_object('pending',pending));
        end if;
    else
        if aid is distinct from (p->>'attemptId')::uuid or ctx->>'status' is distinct from 'active'
            or aid is distinct from (ctx#>>'{game,attemptId}')::uuid then return '{"error":"ATTEMPT_NOT_ACTIVE"}'; end if;
        if p_endpoint='answer-submit' then
            insert into public.answer_submissions(attempt_id,question_version_id,requirement_id,answer,is_correct)
                values(aid,(sub->>'questionVersionId')::uuid,(sub->>'requirementId')::uuid,sub->'answer',(resp->>'correct')::boolean);
            if resp->>'requirementOutcome'<>'pending_retry' then
                insert into public.requirement_results(attempt_id,requirement_id,outcome,reinforcement_granted)
                    values(aid,(sub->>'requirementId')::uuid,resp->>'requirementOutcome',(resp->>'reinforcementGranted')::int);
            end if;
            if (p_change->>'passed')::boolean and g->>'mode'<>'practice' then
                insert into public.activity_events(class_id,student_id,kind,payload)
                    select s.class_id,s.id,case when a.mode='contest' then 'contest_completed' else 'mission_completed' end,
                        jsonb_build_object('assignmentId',a.assignment_id)
                    from public.students s join public.attempts a on a.student_id=s.id where a.id=aid and not a.learning_passed;
            end if;
        elsif p_endpoint='wave-start' then
            insert into public.wave_deployments(attempt_id,wave,reinforcement)
                values(aid,wave_no,(resp#>>'{deployment,reinforcement}')::int);
            insert into public.combat_commands(attempt_id,wave,seq,kind,slot_id,tower_type,squad_id,squad_type,rally_point_id,cost)
                select aid,wave_no,(x->>'seq')::int,x->>'kind',(x->>'slotId')::int,x->>'towerType',
                    (x->>'squadId')::int,x->>'squadType',(x->>'rallyPointId')::int,(x->>'cost')::int
                from jsonb_array_elements(p_change->'commands') x;
        elsif p_endpoint='wave-checkpoint' then
            before_hp:=(ctx#>>'{game,baseHp}')::int;
            insert into public.wave_checkpoints(attempt_id,wave,town_hall_hp_before,town_hall_hp_after,
                enemy_kills_by_type,robots_alive_by_squad,lowest_structure_hp,ticks,sim_hash,flags)
                values(aid,wave_no,before_hp,(g->>'baseHp')::int,p->'enemyKillsByType',p->'robotsAliveBySquad',
                    p->'lowestStructureHp',(p->>'ticks')::int,p->>'simHash',flags_in);
        elsif p_endpoint='attempt-finish' and g->>'mode'<>'contest' then
            select id into land from public.islands where student_id=p_user for update;
            update public.buildings t set status=x->>'status',repair_cost=(x->>'cost')::int,updated_at=now()
                from jsonb_array_elements(resp->'repair') x where t.island_id=land and t.id=(x->>'buildingId')::uuid
                and (t.status<>'ruined' or x->>'status'='ruined')
                and (t.status,t.repair_cost) is distinct from (x->>'status',(x->>'cost')::int);
            if found then update public.islands set island_version=island_version+1 where id=land; end if;
        end if;
        update public.attempts set game=g||jsonb_build_object('pending',pending),last_write=now(),
            phase=g->>'phase',current_wave=(g->>'currentWave')::int,reinforcement=(g#>>'{funds,balance}')::int,
            base_hp=(g->>'baseHp')::int,combat_outcome=g->>'combatOutcome',learning_passed=(p_change->>'passed')::boolean,
            flags=flags||flags_in,state=case when p_endpoint='attempt-finish' then 'completed' else state end,
            ended_at=case when p_endpoint='attempt-finish' then now() end where id=aid and student_id=p_user;
        if p_endpoint in ('answer-submit','wave-checkpoint') then
            perform app.game_reward(p_user,k,aid,ctx,resp#>'{rewards,0}');
        end if;
    end if;
    if pending->>'questionVersionId' is not null then
        insert into public.attempt_questions(attempt_id,question_version_id,requirement_id,served_role)
            values(aid,(pending->>'questionVersionId')::uuid,(pending->>'requirementId')::uuid,pending->>'role')
            on conflict do nothing;
    end if;
    insert into public.command_log(user_id,idempotency_key,endpoint,request_hash,response) values(p_user,k,p_endpoint,digest,resp);
    return jsonb_build_object('response',resp);
end;
$$;
revoke execute on function public.game_command(uuid,text,jsonb,text,jsonb) from public,anon,authenticated;
grant execute on function public.game_command(uuid,text,jsonb,text,jsonb) to service_role;
