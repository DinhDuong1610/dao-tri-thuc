create table public.question_sets (
    id uuid primary key default gen_random_uuid(),
    code text not null unique,
    title text not null,
    subject text not null check (subject = 'python'),
    grade int not null check (grade > 0),
    reward_scope_id text not null unique,
    created_by uuid not null references public.teachers,
    created_at timestamptz not null default now()
);

create table public.set_versions (
    id uuid primary key default gen_random_uuid(),
    set_id uuid not null references public.question_sets,
    version_no int not null check (version_no > 0),
    content_hash text not null check (content_hash ~ '^[0-9a-f]{64}$'),
    pass_threshold int not null check (pass_threshold > 0),
    mandatory_requirement_ids text[] not null default '{}',
    wave_group_sizes int[] not null check (cardinality(wave_group_sizes) between 1 and 3
        and array_position(wave_group_sizes, null) is null and 0 < all(wave_group_sizes)),
    approved_by text not null,
    approved_at timestamptz not null,
    imported_by uuid not null references public.teachers,
    imported_at timestamptz not null default now(),
    supersedes_id uuid,
    unique (set_id, version_no),
    unique (set_id, content_hash),
    unique (set_id, id),
    foreign key (set_id, supersedes_id) references public.set_versions(set_id, id)
);

create table public.requirements (
    id uuid primary key default gen_random_uuid(),
    set_version_id uuid not null references public.set_versions,
    code text not null,
    title text not null,
    wave_group int not null check (wave_group between 1 and 3),
    ord int not null,
    is_mandatory boolean not null default false,
    unique (set_version_id, code),
    unique (set_version_id, ord)
);

create table public.question_versions (
    id uuid primary key default gen_random_uuid(),
    requirement_id uuid not null references public.requirements,
    code text not null,
    role text not null,
    variant_ord int not null,
    kind text not null check (kind in ('singleChoice','trueFalse','shortAnswer')),
    prompt text not null,
    code_block text,
    options jsonb check (jsonb_typeof(options) = 'array'),
    explanation text not null,
    check ((role = 'original' and variant_ord = 0) or (role = 'variant' and variant_ord > 0)),
    unique (requirement_id, code),
    unique (requirement_id, variant_ord),
    unique (id, requirement_id, role)
);

create table public.question_keys (
    question_version_id uuid primary key references public.question_versions,
    answer jsonb not null check (jsonb_typeof(answer) = 'object'),
    answer_display text not null
);

create function app.reject_content_change() returns trigger language plpgsql set search_path = '' as $$
begin
    raise exception 'Immutable content version' using errcode = '55000';
end;
$$;
revoke execute on function app.reject_content_change() from public, anon, authenticated;
do $$
declare t text;
begin
    foreach t in array array['set_versions','requirements','question_versions','question_keys'] loop
        execute format('create trigger immutable_content before update or delete on public.%I
                        for each row execute function app.reject_content_change()', t);
    end loop;
end;
$$;

create table public.assignments (
    id uuid primary key default gen_random_uuid(),
    class_id uuid not null references public.classes,
    set_version_id uuid not null references public.set_versions,
    kind text not null check (kind in ('mission','contest')),
    title text not null,
    due_at timestamptz,
    created_by uuid not null references public.teachers,
    created_at timestamptz not null default now(),
    archived_at timestamptz
);
create index assignments_class_idx on public.assignments(class_id);
create index assignments_version_idx on public.assignments(set_version_id);
