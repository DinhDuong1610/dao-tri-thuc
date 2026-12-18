create table public.attempts (
    id uuid primary key default gen_random_uuid(),
    student_id uuid not null references public.students,
    assignment_id uuid not null references public.assignments,
    mode text not null check (mode in ('mission','practice','contest','makeup')),
    state text not null default 'active' check (state in ('active','completed','abandoned','locked')),
    phase text not null default 'questions' check (phase in ('questions','deploying','wave_running','review','result')),
    current_wave int not null default 1 check (current_wave between 1 and 3),
    seed bigint not null check (seed between 0 and 4294967295),
    config_version text not null,
    layout_id text not null,
    config_snapshot jsonb not null check (jsonb_typeof(config_snapshot) = 'object'),
    buildings_snapshot jsonb not null check (jsonb_typeof(buildings_snapshot) = 'array'),
    structures_snapshot jsonb not null check (jsonb_typeof(structures_snapshot) = 'array'),
    workshop_level int not null check (workshop_level >= 0),
    workshop_pct int not null check (workshop_pct >= 0),
    starting_reinforcement int not null check (starting_reinforcement >= 0),
    reinforcement int not null check (reinforcement >= 0),
    starting_town_hall_hp int not null check (starting_town_hall_hp > 0),
    base_hp int not null check (base_hp between 0 and starting_town_hall_hp),
    combat_outcome text not null default 'pending' check (combat_outcome in ('pending','won','lost','none')),
    learning_passed boolean not null default false,
    flags text[] not null default '{}',
    started_at timestamptz not null default now(),
    ended_at timestamptz,
    unique (student_id, id),
    check (mode <> 'contest' or (workshop_level = 0 and workshop_pct = 0 and layout_id = 'standard'))
);
create unique index attempts_active on public.attempts(student_id, assignment_id) where state = 'active';
create unique index attempts_scored on public.attempts(student_id, assignment_id) where mode = 'contest';
create index attempts_assignment_idx on public.attempts(assignment_id);

create table public.attempt_questions (
    attempt_id uuid not null references public.attempts,
    requirement_id uuid not null,
    question_version_id uuid not null,
    served_role text not null,
    served_at timestamptz not null default now(),
    primary key (attempt_id, question_version_id),
    unique (attempt_id, question_version_id, requirement_id),
    foreign key (question_version_id, requirement_id, served_role)
        references public.question_versions(id, requirement_id, role)
);

create table public.answer_submissions (
    id uuid primary key default gen_random_uuid(),
    attempt_id uuid not null,
    question_version_id uuid not null,
    requirement_id uuid not null,
    answer jsonb not null,
    is_correct boolean not null,
    submitted_at timestamptz not null default now(),
    regraded_from uuid references public.question_versions,
    unique (attempt_id, question_version_id),
    foreign key (attempt_id, question_version_id, requirement_id)
        references public.attempt_questions(attempt_id, question_version_id, requirement_id)
);

create table public.requirement_results (
    attempt_id uuid not null references public.attempts,
    requirement_id uuid not null references public.requirements,
    outcome text not null check (outcome in ('first_try','after_retry','not_met')),
    reinforcement_granted int not null check (reinforcement_granted >= 0),
    decided_at timestamptz not null default now(),
    regrade_outcome text check (regrade_outcome in ('first_try','after_retry','not_met')),
    primary key (attempt_id, requirement_id)
);

-- A deployed wave may have no commands and no checkpoint yet.
create table public.wave_deployments (
    attempt_id uuid not null references public.attempts,
    wave int not null check (wave between 1 and 3),
    reinforcement int not null check (reinforcement >= 0),
    deployed_at timestamptz not null default now(),
    primary key (attempt_id, wave)
);

create table public.combat_commands (
    attempt_id uuid not null,
    seq int not null check (seq > 0),
    wave int not null,
    kind text not null,
    slot_id int check (slot_id between 1 and 5),
    tower_type text,
    squad_id int check (squad_id > 0),
    squad_type text,
    rally_point_id int check (rally_point_id > 0),
    cost int not null check (cost >= 0),
    created_at timestamptz not null default now(),
    primary key (attempt_id, seq),
    foreign key (attempt_id, wave) references public.wave_deployments,
    check (case kind
        when 'placeTower' then slot_id is not null and tower_type is not null
            and num_nonnulls(squad_id, squad_type, rally_point_id) = 0
        when 'upgradeTower' then slot_id is not null
            and num_nonnulls(tower_type, squad_id, squad_type, rally_point_id) = 0
        when 'buySquad' then squad_id is not null and squad_type is not null
            and num_nonnulls(slot_id, tower_type, rally_point_id) = 0
        when 'setRally' then squad_id is not null and rally_point_id is not null and cost = 0
            and num_nonnulls(slot_id, tower_type, squad_type) = 0
        else false end)
);
create unique index combat_squad_purchase on public.combat_commands(attempt_id, squad_id) where kind = 'buySquad';

-- All three checkpoint maps have integer counters. Exact key sets and
-- cross-wave bounds depend on the snapshot and are checked by wave-checkpoint.
create domain app.counter_map as jsonb check (
    jsonb_typeof(value) = 'object' and
    not jsonb_path_exists(value, '$.* ? (@.type() != "number" || @ < 0 || @ != @.floor())')
);

create table public.wave_checkpoints (
    attempt_id uuid not null,
    wave int not null,
    town_hall_hp_before int not null check (town_hall_hp_before > 0),
    town_hall_hp_after int not null check (town_hall_hp_after between 0 and town_hall_hp_before),
    enemy_kills_by_type app.counter_map not null,
    robots_alive_by_squad app.counter_map not null,
    lowest_structure_hp app.counter_map not null,
    ticks int not null check (ticks >= 0),
    sim_hash text not null check (sim_hash ~ '^[0-9a-f]{64}$'),
    flags text[] not null default '{}',
    reported_at timestamptz not null default now(),
    primary key (attempt_id, wave),
    foreign key (attempt_id, wave) references public.wave_deployments
);
