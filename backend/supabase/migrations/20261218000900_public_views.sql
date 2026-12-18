-- Invoker views cannot widen RLS on private rows. Project only public fields,
-- after checking membership inside each helper, even for direct SQL callers.
create function app.region_islands() returns table (
    class_id uuid, student_id uuid, slot int, display_name text, island_name text,
    island_level int, build_score bigint, rank bigint, missions_completed bigint,
    contests_completed bigint, badges text[], online boolean
) language sql stable security definer set search_path = '' as $$
    select s.class_id, s.id, s.region_slot, s.display_name, coalesce(i.name, 'Đảo của ' || s.display_name),
        (select count(*)::int from jsonb_array_elements_text(coalesce(
            (select value -> 'islandLevelThresholds' from public.app_config where key = 'island.catalog'),
            '[0]'::jsonb)) as thresholds(points) where points::int <= score.total),
        score.total, rank() over (partition by s.class_id order by score.total desc),
        progress.missions, progress.contests,
        array(select b.tier from public.badges b where b.student_id = s.id order by b.awarded_at, b.id),
        coalesce(s.last_seen_at >= now() - interval '30 seconds', false)
    from public.students s join public.islands i on i.student_id = s.id
    cross join lateral (
        select coalesce(sum(b.invested), 0) as total from public.buildings b where b.island_id = i.id
    ) score
    cross join lateral (
        select count(distinct a.assignment_id) filter (where a.mode in ('mission','makeup')) as missions,
               count(distinct a.assignment_id) filter (where a.mode = 'contest') as contests
        from public.attempts a join public.assignments x on x.id = a.assignment_id
        where a.student_id = s.id and x.class_id = s.class_id and a.learning_passed
    ) progress
    where app.in_class(s.class_id)
$$;

create function app.region_buildings() returns table (
    student_id uuid, island_id uuid, id uuid, type text, level int, cell_x int, cell_y int,
    rotation int, stored boolean, status text, repair_cost int
) language sql stable security definer set search_path = '' as $$
    select s.id, i.id, b.id, b.type, b.level, b.cell_x, b.cell_y, b.rotation, b.stored, b.status, b.repair_cost
    from public.students s join public.islands i on i.student_id = s.id
    join public.buildings b on b.island_id = i.id where app.in_class(s.class_id)
$$;

create function app.contest_board() returns table (
    contest_id uuid, student_id uuid, display_name text, island_name text, score bigint, rank bigint, badge text
) language sql stable security definer set search_path = '' as $$
    with scores as (
        select c.id as contest_id, s.id as student_id, s.display_name,
            coalesce(i.name, 'Đảo của ' || s.display_name) as island_name, b.tier,
            (select coalesce(sum(case coalesce(r.regrade_outcome, r.outcome)
                when 'first_try' then 10 when 'after_retry' then 6 else 0 end), 0)
                from public.requirement_results r where r.attempt_id = a.id)
            + a.base_hp::bigint * 10 / a.starting_town_hall_hp
            + case when a.combat_outcome = 'won' then 20 else 0 end as score
        from public.contests c join public.assignments x on x.id = c.assignment_id
        join public.attempts a on a.assignment_id = x.id and a.mode = 'contest'
        join public.students s on s.id = a.student_id and s.class_id = x.class_id
        join public.islands i on i.student_id = s.id
        left join public.badges b on b.student_id = s.id and b.contest_id = c.id
        where app.in_class(x.class_id)
    )
    select contest_id, student_id, display_name, island_name, score,
        rank() over (partition by contest_id order by score desc), tier from scores
$$;

revoke execute on function app.region_islands(), app.region_buildings(), app.contest_board()
    from public, anon, authenticated;
grant execute on function app.region_islands(), app.region_buildings(), app.contest_board()
    to authenticated, service_role;

create view public.v_region_islands with (security_invoker = true) as select * from app.region_islands();
create view public.v_region_buildings with (security_invoker = true) as select * from app.region_buildings();
create view public.v_contest_board with (security_invoker = true) as select * from app.contest_board();
revoke all on public.v_region_islands, public.v_region_buildings, public.v_contest_board
    from public, anon, authenticated;
grant select on public.v_region_islands, public.v_region_buildings, public.v_contest_board
    to authenticated, service_role;
