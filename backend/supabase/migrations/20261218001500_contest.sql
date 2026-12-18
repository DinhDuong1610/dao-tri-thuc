-- Cron has no auth.uid(). Keep the unfiltered calculation private and use
-- exactly the same rows for settlement and the classroom projection.
create function app.contest_scores(target uuid) returns table (
    student_id uuid, display_name text, island_name text, score bigint, rank bigint
) language sql stable set search_path = '' as $$
    with scores as (
        select s.id,s.display_name,coalesce(i.name,'Đảo của '||s.display_name) island_name,
            (select coalesce(sum(case coalesce(r.regrade_outcome,r.outcome)
                when 'first_try' then 10 when 'after_retry' then 6 else 0 end),0)
                from public.requirement_results r where r.attempt_id=a.id)
            + a.base_hp::bigint*10/a.starting_town_hall_hp
            + case when a.combat_outcome='won' then 20 else 0 end points
        from public.contests c join public.assignments j on j.id=c.assignment_id
        join public.attempts a on a.assignment_id=j.id and a.mode='contest'
        join public.students s on s.id=a.student_id and s.class_id=j.class_id
        join public.islands i on i.student_id=s.id where c.id=target
    )
    select id,display_name,island_name,points,rank() over(order by points desc) from scores
$$;

create or replace function app.contest_board() returns table (
    contest_id uuid, student_id uuid, display_name text, island_name text, score bigint, rank bigint, badge text
) language sql stable security definer set search_path = '' as $$
    select c.id,r.student_id,r.display_name,r.island_name,r.score,r.rank,b.tier
    from public.contests c join public.assignments j on j.id=c.assignment_id
    cross join lateral app.contest_scores(c.id) r
    left join public.badges b on b.student_id=r.student_id and b.contest_id=c.id and c.state='finalized'
    where app.in_class(j.class_id)
$$;

create function public.get_contest_board(p_contest_id uuid) returns jsonb
language plpgsql stable security definer set search_path = '' as $$
declare ct public.contests;
begin
    select c.* into ct from public.contests c join public.assignments j on j.id=c.assignment_id
        where c.id=p_contest_id and (app.teaches(j.class_id) or exists(
            select from public.students s where s.id=auth.uid() and s.class_id=j.class_id and s.status='active'));
    if not found then perform app.reject('FORBIDDEN'); end if;
    return jsonb_build_object('state',app.live_state(ct),'rows',coalesce((
        select jsonb_agg(jsonb_build_object('studentId',student_id,'displayName',display_name,
            'islandName',island_name,'score',score,'rank',rank,'badge',badge)
            order by rank,display_name collate "C",student_id)
        from public.v_contest_board where contest_id=ct.id),'[]'));
end;
$$;

create function app.finalize_contest(target uuid, manual boolean) returns void
language plpgsql set search_path = '' as $$
declare
    ct public.contests; cid uuid; winner record; amount int; tier_name text; funds int; entry_id bigint;
begin
    -- game_context takes FOR SHARE on this row before writing any attempt.
    select * into strict ct from public.contests where id=target for update;
    if ct.state='finalized' then return; end if;
    if ct.state='open' and (manual or ct.closes_at<=now()) then
        update public.contests set state='closed',closed_at=least(now(),closes_at),
            closed_reason=case when closes_at<=now() then 'timeout' else 'teacher' end
            where id=target returning * into ct;
    end if;
    if ct.state<>'closed' then perform app.reject('INVALID_STATE'); end if;
    select class_id into strict cid from public.assignments where id=ct.assignment_id;
    update public.attempts set state='locked',phase='result',reinforcement=0,ended_at=ct.closed_at
        where assignment_id=ct.assignment_id and mode='contest' and state='active';
    for winner in select * from app.contest_scores(target) r where r.rank<=3 and r.score>0
        and not exists(select from public.contest_rank_claims h
            where h.contest_id=target and h.student_id=r.student_id) order by r.student_id
    loop
        amount:=(array[30,20,10])[winner.rank];
        tier_name:=(array['gold','silver','bronze'])[winner.rank];
        update public.wallets set balance=balance+amount,updated_at=now()
            where student_id=winner.student_id returning balance into strict funds;
        insert into public.ledger_entries(user_id,delta,balance_after,kind,ref,idempotency_key)
            values(winner.student_id,amount,funds,'contest_rank',
                jsonb_build_object('contestId',target,'rank',winner.rank),gen_random_uuid()) returning id into entry_id;
        insert into public.contest_rank_claims(student_id,contest_id,rank,ledger_entry_id)
            values(winner.student_id,target,winner.rank,entry_id);
        insert into public.badges(student_id,contest_id,tier) values(winner.student_id,target,tier_name);
        insert into public.activity_events(class_id,student_id,kind,payload)
            values(cid,winner.student_id,'badge_awarded',jsonb_build_object('contestId',target,'tier',tier_name));
    end loop;
    update public.contests set state='finalized',finalized_at=now() where id=target;
end;
$$;

create function app.contest_tick() returns void language plpgsql security definer set search_path = '' as $$
declare job record;
begin
    for job in select c.id,j.class_id from public.contests c join public.assignments j on j.id=c.assignment_id
        where c.state='closed' or (c.state='open' and c.closes_at<=now()) order by j.class_id,c.id
    loop
        -- Match game_command's student-before-contest lock order. Badge
        -- and activity FKs will need these same key locks during payout.
        perform from public.students where class_id=job.class_id order by id for key share;
        perform from public.contests where id=job.id for update skip locked;
        if found then perform app.finalize_contest(job.id,false); end if;
    end loop;
end;
$$;

create function app.teacher_contest(p jsonb, op text) returns jsonb language plpgsql set search_path = '' as $$
declare
    u uuid:=auth.uid(); cid uuid; ct public.contests; result jsonb;
    k uuid; prior public.command_log; digest text;
begin
    perform from public.teachers where id=u for update;
    if not found then perform app.reject('FORBIDDEN'); end if;
    select j.class_id into cid from public.assignments j join public.contests c on c.assignment_id=j.id
        join public.classes t on t.id=j.class_id where c.id=(p->>'contestId')::uuid and t.teacher_id=u
        and t.archived_at is null and j.archived_at is null and j.kind='contest';
    if not found then perform app.reject('FORBIDDEN'); end if;
    k:=(p->>'idempotencyKey')::uuid;
    digest:=encode(sha256(convert_to(p::text,'UTF8')),'hex');
    select * into prior from public.command_log where user_id=u and idempotency_key=k;
    if found then
        if prior.endpoint<>op or prior.request_hash<>digest then perform app.reject('IDEMPOTENCY_MISMATCH'); end if;
        return prior.response;
    end if;
    if op='contest_close' then
        perform from public.students where class_id=cid order by id for key share;
    end if;
    select * into strict ct from public.contests where id=(p->>'contestId')::uuid for update;
    if op='contest_open' then
        if ct.state<>'scheduled' then perform app.reject('INVALID_STATE'); end if;
        update public.contests set state='open',opened_at=now(),closes_at=now()+make_interval(mins=>duration_minutes)
            where id=ct.id returning * into ct;
    else
        if ct.state not in ('open','closed') then perform app.reject('INVALID_STATE'); end if;
        perform app.finalize_contest(ct.id,true);
        select * into ct from public.contests where id=ct.id;
    end if;
    result:=jsonb_build_object('state',ct.state,'openedAt',ct.opened_at,'closesAt',ct.closes_at);
    insert into public.audit_log(class_id,actor_id,action,target)
        values(cid,u,op,jsonb_build_object('contestId',ct.id));
    if k is not null then
        insert into public.command_log(user_id,idempotency_key,endpoint,request_hash,response)
            values(u,k,op,digest,result);
    end if;
    return result;
exception when invalid_text_representation then perform app.reject('VALIDATION_FAILED');
end;
$$;
create function public.contest_open(p jsonb) returns jsonb language sql security definer set search_path = '' as $$
    select app.teacher_contest(p,'contest_open')
$$;
create function public.contest_close(p jsonb) returns jsonb language sql security definer set search_path = '' as $$
    select app.teacher_contest(p,'contest_close')
$$;
revoke execute on function app.contest_scores(uuid),app.finalize_contest(uuid,boolean),app.contest_tick(),
    app.teacher_contest(jsonb,text),public.get_contest_board(uuid),public.contest_open(jsonb),public.contest_close(jsonb)
    from public,anon,authenticated;
grant execute on function public.get_contest_board(uuid),public.contest_open(jsonb),public.contest_close(jsonb)
    to authenticated;
grant execute on function app.contest_tick() to service_role;

create extension if not exists pg_cron;
select cron.schedule('dtt-contest-tick','* * * * *','select app.contest_tick()');
