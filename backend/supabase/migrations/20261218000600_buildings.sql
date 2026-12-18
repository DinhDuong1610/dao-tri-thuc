create table public.buildings (
    id uuid primary key default gen_random_uuid(),
    island_id uuid not null references public.islands,
    type text not null,
    level int not null check (level > 0),
    cell_x int,
    cell_y int,
    rotation int not null default 0 check (rotation between 0 and 3),
    stored boolean not null default false,
    invested int not null check (invested >= 0),
    is_starting boolean not null default false,
    status text not null default 'intact' check (status in ('intact','damaged','ruined')),
    repair_cost int not null default 0 check (repair_cost >= 0),
    created_at timestamptz not null default now(),
    updated_at timestamptz not null default now(),
    check (status <> 'intact' or repair_cost = 0),
    check ((stored and cell_x is null and cell_y is null) or
           (not stored and cell_x is not null and cell_y is not null))
);
create index buildings_island_idx on public.buildings(island_id);
