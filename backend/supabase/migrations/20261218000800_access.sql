-- Scope grants to project tables. Supabase defaults can include TRUNCATE and REFERENCES.
do $$
declare t text;
begin
    foreach t in array array[
        'teachers','classes','regions','students','islands','buildings',
        'question_sets','set_versions','requirements','question_versions','question_keys',
        'assignments','contests','attempts','attempt_questions','answer_submissions',
        'requirement_results','wave_deployments','combat_commands','wave_checkpoints',
        'wallets','ledger_entries','reward_claims','practice_claims','contest_rank_claims','badges',
        'activity_events','command_log','audit_log','client_errors','pilot_events','app_config'
    ] loop
        execute format('alter table public.%I enable row level security', t);
        execute format('revoke all on public.%I from public, anon, authenticated, service_role', t);
        execute format('grant select, insert, update, delete on public.%I to service_role', t);
        if t not in ('question_keys','command_log','client_errors','pilot_events','app_config',
                     'attempts','wave_checkpoints') then
            execute format('grant select on public.%I to authenticated', t);
        end if;
    end loop;
end;
$$;
revoke all on sequence public.ledger_entries_id_seq, public.activity_events_id_seq from public, anon, authenticated;
grant usage on sequence public.ledger_entries_id_seq, public.activity_events_id_seq to service_role;
revoke update, delete on public.ledger_entries, public.audit_log from service_role;

-- These helpers are outside the API schema. Never accept a caller-supplied viewer ID.
create function app.in_class(target uuid) returns boolean
language sql stable security definer set search_path = '' as $$
    select exists (select from public.classes where id = target and teacher_id = auth.uid())
        or exists (select from public.students where id = auth.uid() and class_id = target)
$$;

create function app.teaches(target uuid) returns boolean
language sql stable security definer set search_path = '' as $$
    select exists (select from public.classes where id = target and teacher_id = auth.uid())
$$;

revoke execute on function app.in_class(uuid), app.teaches(uuid) from public, anon, authenticated;
grant usage on schema app to authenticated, service_role;
grant execute on function app.in_class(uuid), app.teaches(uuid) to authenticated, service_role;

create policy self on public.teachers for select to authenticated using (id = (select auth.uid()));
create policy members on public.classes for select to authenticated using (app.in_class(id));
create policy members on public.regions for select to authenticated using (app.in_class(class_id));
create policy student_or_teacher on public.students for select to authenticated
    using (id = (select auth.uid()) or app.teaches(class_id));
create policy members on public.assignments for select to authenticated using (app.in_class(class_id));
create policy members on public.contests for select to authenticated
    using (exists (select from public.assignments a where a.id = assignment_id));
create policy members on public.activity_events for select to authenticated using (app.in_class(class_id));
create policy teacher on public.audit_log for select to authenticated using (app.teaches(class_id));

-- Subqueries inherit the parent's RLS. Only students visible to the viewer qualify.
do $$
declare t text;
begin
    foreach t in array array['islands','wallets','reward_claims','practice_claims','contest_rank_claims','badges'] loop
        execute format('create policy student_or_teacher on public.%I for select to authenticated
                        using (exists (select from public.students s where s.id = student_id))', t);
    end loop;
    foreach t in array array['attempt_questions','answer_submissions','requirement_results',
                             'wave_deployments','combat_commands','wave_checkpoints'] loop
        execute format('create policy visible_attempt on public.%I for select to authenticated
                        using (exists (select a.id from public.attempts a where a.id = attempt_id))', t);
    end loop;
end;
$$;
create policy student_or_teacher on public.ledger_entries for select to authenticated
    using (exists (select from public.students s where s.id = user_id));
create policy visible_island on public.buildings for select to authenticated
    using (exists (select from public.islands i where i.id = island_id));
create policy student_or_teacher on public.attempts for select to authenticated
    using (student_id = (select auth.uid()) or exists (
        select from public.assignments a where a.id = assignment_id and app.teaches(a.class_id)
    ));
grant select (id, student_id, assignment_id, mode, state, phase, current_wave, seed, config_version,
    layout_id, config_snapshot, buildings_snapshot, structures_snapshot, workshop_level, workshop_pct,
    starting_reinforcement, reinforcement, starting_town_hall_hp, base_hp, combat_outcome,
    learning_passed, started_at, ended_at) on public.attempts to authenticated;
grant select (attempt_id, wave, town_hall_hp_before, town_hall_hp_after, enemy_kills_by_type,
    robots_alive_by_squad, lowest_structure_hp, ticks, sim_hash, reported_at)
    on public.wave_checkpoints to authenticated;

create policy teacher on public.set_versions for select to authenticated
    using (imported_by = (select auth.uid()) or exists (
        select from public.assignments a where a.set_version_id = set_versions.id and app.teaches(a.class_id)
    ));
create policy teacher on public.question_sets for select to authenticated
    using (created_by = (select auth.uid()) or exists (
        select from public.set_versions v where v.set_id = question_sets.id
    ));
create policy teacher on public.requirements for select to authenticated
    using (exists (select from public.set_versions v where v.id = set_version_id));
create policy teacher on public.question_versions for select to authenticated
    using (exists (select from public.requirements r where r.id = requirement_id));

-- Server-only tables deliberately have no client policies (default deny).
