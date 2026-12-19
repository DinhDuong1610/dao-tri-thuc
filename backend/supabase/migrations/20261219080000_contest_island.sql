-- D-34: contests share the mission snapshot. Keep all per-column checks.
alter table public.attempts drop constraint attempts_check;

-- Only pre-D-34 contests lack a hall and need the legacy default layout.
-- Export only confirmed waves. Tick counts remain in wave_checkpoints.
create or replace function public.game_audit(p_attempt uuid)
returns jsonb language sql stable security definer set search_path = '' as $$
    select jsonb_build_object(
        'seed',a.seed,
        'snapshot',jsonb_build_object(
            'config',a.config_snapshot,'isContest',a.mode='contest',
            'workshopPct',a.workshop_pct,'startingTownHallHp',a.starting_town_hall_hp)
            ||case when a.mode='contest' and not (a.buildings_snapshot @> '[{"type":"town_hall"}]') then '{}'::jsonb
                else jsonb_build_object('structures',a.structures_snapshot) end,
        'waves',coalesce((
            select jsonb_agg(jsonb_build_object(
                'index',w.wave,'reinforcement',d.reinforcement,
                'commands',coalesce((
                    select jsonb_agg(jsonb_strip_nulls(jsonb_build_object(
                        'type',case when c.kind='setRally' then 'setRallyPoint' else c.kind end,
                        'slotId',c.slot_id,'towerId',c.tower_type,'squadId',c.squad_id,'squadTypeId',c.squad_type,
                        'rallyPointId',case when c.kind='buySquad'
                            then (a.config_snapshot#>>'{layouts,0,rallyPoints,0,id}')::int else c.rally_point_id end
                    )) order by c.seq) from public.combat_commands c
                    where c.attempt_id=w.attempt_id and c.wave=w.wave
                ),'[]'),
                'reported',jsonb_build_object('townHallHpAfter',w.town_hall_hp_after,
                    'enemyKillsByType',w.enemy_kills_by_type,'robotsAliveBySquad',w.robots_alive_by_squad,
                    'lowestStructureHp',w.lowest_structure_hp,'simHash',w.sim_hash,'won',w.town_hall_hp_after>0)
            ) order by w.wave)
            from public.wave_checkpoints w join public.wave_deployments d using(attempt_id,wave)
            where w.attempt_id=a.id
        ),'[]')
    ) from public.attempts a where a.id=p_attempt
$$;
revoke execute on function public.game_audit(uuid) from public,anon,authenticated;
grant execute on function public.game_audit(uuid) to service_role;

-- Match the Edge score against full HP even for a damaged hall.
-- Cron has no auth.uid(). Keep the unfiltered calculation private and use
-- exactly the same rows for settlement and the classroom projection.
create or replace function app.contest_scores(target uuid) returns table (
    student_id uuid, display_name text, island_name text, score bigint, rank bigint
) language sql stable set search_path = '' as $$
    with scores as (
        select s.id,s.display_name,coalesce(i.name,'Đảo của '||s.display_name) island_name,
            (select coalesce(sum(case coalesce(r.regrade_outcome,r.outcome)
                when 'first_try' then 10 when 'after_retry' then 6 else 0 end),0)
                from public.requirement_results r where r.attempt_id=a.id)
            + a.base_hp::bigint*10/coalesce((a.config_snapshot->>'baseHp')::int,a.starting_town_hall_hp)
            + case when a.combat_outcome='won' then 20 else 0 end points
        from public.contests c join public.assignments j on j.id=c.assignment_id
        join public.attempts a on a.assignment_id=j.id and a.mode='contest'
        join public.students s on s.id=a.student_id and s.class_id=j.class_id
        join public.islands i on i.student_id=s.id where c.id=target
    )
    select id,display_name,island_name,points,rank() over(order by points desc) from scores
$$;
