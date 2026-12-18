-- Export only confirmed waves. Tick counts remain in wave_checkpoints.
create function public.game_audit(p_attempt uuid)
returns jsonb language sql stable security definer set search_path = '' as $$
    select jsonb_build_object(
        'seed',a.seed,
        'snapshot',jsonb_build_object(
            'config',a.config_snapshot,'isContest',a.mode='contest',
            'workshopPct',a.workshop_pct,'startingTownHallHp',a.starting_town_hall_hp)
            ||case when a.mode='contest' then '{}'::jsonb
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
