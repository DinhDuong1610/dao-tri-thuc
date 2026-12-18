-- D-30. Same standard layout and name blocklist as the previous snapshot.
update public.app_config set value=$catalog${
  "schemaVersion": 1,
  "configVersion": "0.3.1",
  "status": "pm-approved-2026-11-28; grid 24x14 pm-approved-2026-12-10",
  "docs": "docs/design/GAME_RULES.md#6",
  "grid": { "cols": 24, "rows": 14, "cellMm": 2000 },
  "buildingLevelCappedByTownHall": true,
  "name": {
    "minLength": 2,
    "maxLength": 24,
    "blocklistFile": "content/config/name-blocklist.txt",
    "studentSetsOnce": true,
    "teacherCanEdit": true
  },
  "starting": [
    { "type": "town_hall", "level": 2, "cell": [21, 6], "rotation": 0 },
    { "type": "barracks", "level": 1, "cell": [0, 0], "rotation": 0 },
    { "type": "storage", "level": 1, "cell": [2, 7], "rotation": 0 }
  ],
  "catalog": [
    { "type": "town_hall", "category": "essential", "footprint": [2, 2], "max": 1, "movable": false, "storable": false, "startLevel": 2, "levels": [{ "level": 3, "cost": 120 }, { "level": 4, "cost": 200 }] },
    { "type": "workshop", "category": "combat", "footprint": [2, 2], "max": 1, "movable": true, "storable": true, "levels": [{ "level": 1, "cost": 60 }, { "level": 2, "cost": 30 }, { "level": 3, "cost": 80 }], "effect": { "damagePctPerLevel": 15, "appliesInContest": false } },
    { "type": "barracks", "category": "essential", "footprint": [2, 2], "max": 1, "movable": true, "storable": false, "startLevel": 1, "levels": [{ "level": 2, "cost": 70 }, { "level": 3, "cost": 120 }] },
    { "type": "storage", "category": "essential", "footprint": [2, 1], "max": 1, "movable": true, "storable": false, "startLevel": 1, "levels": [{ "level": 2, "cost": 50 }, { "level": 3, "cost": 90 }] },
    { "type": "dock", "category": "prestige", "footprint": [2, 1], "max": 1, "movable": true, "storable": true, "edgeOnly": true, "levels": [{ "level": 1, "cost": 80 }] },
    { "type": "watchtower", "category": "prestige", "footprint": [1, 1], "max": 2, "movable": true, "storable": true, "levels": [{ "level": 1, "cost": 60 }] },
    { "type": "house", "category": "decor", "footprint": [1, 1], "max": 3, "movable": true, "storable": true, "levels": [{ "level": 1, "cost": 25 }] },
    { "type": "crystal", "category": "decor", "footprint": [1, 1], "max": 3, "movable": true, "storable": true, "levels": [{ "level": 1, "cost": 15 }] },
    { "type": "tree", "category": "decor", "footprint": [1, 1], "max": 4, "movable": true, "storable": true, "levels": [{ "level": 1, "cost": 10 }] },
    { "type": "crate", "category": "decor", "footprint": [1, 1], "max": 6, "movable": true, "storable": true, "levels": [{ "level": 1, "cost": 5 }] },
    { "type": "library", "category": "prestige", "footprint": [2, 2], "max": 1, "movable": true, "storable": true, "minTownHallLevel": 2, "levels": [{ "level": 1, "cost": 70 }, { "level": 2, "cost": 60 }, { "level": 3, "cost": 100 }] },
    { "type": "forge", "category": "prestige", "footprint": [2, 2], "max": 1, "movable": true, "storable": true, "minTownHallLevel": 2, "levels": [{ "level": 1, "cost": 60 }, { "level": 2, "cost": 50 }, { "level": 3, "cost": 90 }] },
    { "type": "windmill", "category": "prestige", "footprint": [2, 2], "max": 1, "movable": true, "storable": true, "levels": [{ "level": 1, "cost": 45 }] },
    { "type": "fountain", "category": "decor", "footprint": [2, 2], "max": 1, "movable": true, "storable": true, "levels": [{ "level": 1, "cost": 30 }] },
    { "type": "dock_grand", "category": "prestige", "footprint": [2, 4], "max": 1, "movable": true, "storable": true, "requiresAdjacentBuilding": "dock", "levels": [{ "level": 1, "cost": 90 }] },
    { "type": "statue", "category": "decor", "footprint": [1, 1], "max": 2, "movable": true, "storable": true, "levels": [{ "level": 1, "cost": 20 }] },
    { "type": "torch", "category": "decor", "footprint": [1, 1], "max": 6, "movable": true, "storable": true, "levels": [{ "level": 1, "cost": 5 }] },
    { "type": "fence_long", "category": "decor", "footprint": [1, 2], "max": 6, "movable": true, "storable": true, "levels": [{ "level": 1, "cost": 5 }] },
    { "type": "cart", "category": "decor", "footprint": [1, 1], "max": 2, "movable": true, "storable": true, "levels": [{ "level": 1, "cost": 10 }] },
    { "type": "class_flag", "category": "decor", "footprint": [1, 1], "max": 1, "movable": true, "storable": true, "levels": [{ "level": 1, "cost": 10 }] }
  ],
  "islandLevelThresholds": [0, 100, 250, 450, 700, 1000],
  "blocked": [[0,0],[0,1],[0,2],[0,3],[0,4],[0,5],[0,6],[0,7],[0,8],[0,9],[0,10],[0,11],[0,12],[0,13],[1,0],[1,3],[1,13],[2,0],[2,3],[2,13],[3,0],[3,3],[3,13],[4,0],[4,3],[4,5],[4,13],[5,0],[5,3],[5,13],[6,0],[6,3],[6,13],[7,0],[7,4],[7,5],[7,6],[7,7],[7,8],[7,9],[7,13],[8,10],[8,13],[9,0],[9,8],[9,10],[9,13],[10,0],[10,10],[10,13],[11,0],[11,10],[11,12],[11,13],[12,0],[12,10],[12,13],[13,0],[13,10],[13,13],[14,0],[14,10],[14,13],[15,0],[15,8],[15,9],[15,13],[16,0],[16,7],[16,13],[17,0],[17,5],[17,7],[17,13],[18,0],[18,7],[18,9],[18,13],[19,0],[19,7],[20,0],[20,7],[20,13],[21,0],[21,7],[21,13],[22,0],[22,13],[23,0],[23,1],[23,2],[23,3],[23,4],[23,5],[23,6],[23,7],[23,8],[23,9],[23,10],[23,11],[23,12],[23,13]],
  "blockedWords": ["admin", "giaovien"]
}$catalog$::jsonb,updated_at=now()
where key='island.catalog';

create or replace function public.island_command(p jsonb) returns jsonb
language plpgsql security definer set search_path = '' as $$
declare
    u uuid:=auth.uid(); cid uuid; k uuid; prior public.command_log; digest text;
    land public.islands; b public.buildings; cfg jsonb; spec jsonb;
    cmd jsonb:=p->'command'; op text:=cmd->>'kind'; price int:=0; funds int;
    old_rank bigint; new_rank bigint; result jsonb; entry jsonb; name_in text; missing_type text;
begin
    perform from public.students where id=u for update;
    cid:=app.student_class();
    k:=(p->>'idempotencyKey')::uuid;
    if k is null or p ?| array['studentId','islandId'] or cmd ?| array['studentId','islandId'] then
        perform app.reject('VALIDATION_FAILED');
    end if;
    digest:=encode(sha256(convert_to(p::text,'UTF8')),'hex');
    select * into prior from public.command_log where user_id=u and idempotency_key=k;
    if found then
        if prior.endpoint<>'island_command' or prior.request_hash<>digest then
            perform app.reject('IDEMPOTENCY_MISMATCH');
        end if;
        return prior.response;
    end if;
    select balance into strict funds from public.wallets where student_id=u for update;
    select * into strict land from public.islands where student_id=u for update;
    if p->'expectedVersion' is distinct from to_jsonb(land.island_version) then perform app.reject('VERSION_CONFLICT'); end if;
    select value into strict cfg from public.app_config where key='island.catalog';
    if op in ('build','upgrade') then
        -- Serialize rank changes within a class.
        perform from public.regions where class_id=cid for update;
        select rank into old_rank from public.v_region_islands where student_id=u;
    end if;
    if op='rename' then
        if land.name_set_at is not null or land.name is not null then perform app.reject('NAME_ALREADY_SET'); end if;
        if jsonb_typeof(cmd->'name') is distinct from 'string' then perform app.reject('VALIDATION_FAILED'); end if;
        name_in:=app.island_name(cmd->>'name');
        update public.islands set name=name_in,name_set_at=now() where id=land.id;
    elsif op='save_layout' then
        perform app.place_buildings(land.id,cfg,cmd->'placements',op,0);
    elsif op in ('build','upgrade','repair','store','place_stored','move','rotate') then
        if op='build' then
            b.type:=cmd->>'type';
        else
            select * into b from public.buildings where island_id=land.id and id::text=cmd->>'buildingId' for update;
            if not found then perform app.reject('INVALID_BUILDING'); end if;
        end if;
        select t into spec from jsonb_array_elements(cfg->'catalog') t where t->>'type'=b.type;
        if not found then perform app.reject('INVALID_BUILDING'); end if;
        if op='build' then
            if (select count(*) from public.buildings where island_id=land.id and type=b.type)>=(spec->>'max')::int
                or spec->>'startLevel' is not null then perform app.reject('LIMIT_REACHED'); end if;
            price:=(spec#>>'{levels,0,cost}')::int;
            if (spec->>'minTownHallLevel')::int>1 and not exists(
                select from public.buildings where island_id=land.id and type='town_hall'
                    and level>=(spec->>'minTownHallLevel')::int
            ) then perform app.reject('LEVEL_CAP',null,price); end if;
            insert into public.buildings(island_id,type,level,stored,invested)
                values(land.id,b.type,1,true,price) returning * into b;
            cmd:=cmd||jsonb_build_object('buildingId',b.id);
        elsif op='upgrade' then
            if b.status<>'intact' then perform app.reject('REPAIR_REQUIRED'); end if;
            select (l->>'cost')::int into price from jsonb_array_elements(spec->'levels') l
                where (l->>'level')::int=b.level+1;
            if not found then perform app.reject('MAX_LEVEL'); end if;
            if b.type<>'town_hall' and not exists(select from public.buildings
                where island_id=land.id and type='town_hall' and level>b.level) then
                perform app.reject('LEVEL_CAP',null,price);
            end if;
            update public.buildings set level=level+1,invested=invested+price,updated_at=now()
                where id=b.id returning * into b;
        elsif op='repair' then
            if b.status='intact' then perform app.reject('NOT_DAMAGED'); end if;
            price:=b.repair_cost;
            update public.buildings set status='intact',repair_cost=0,updated_at=now() where id=b.id;
        elsif op='store' then
            if b.stored or not (spec->>'storable')::boolean then perform app.reject('NOT_STORABLE'); end if;
            update public.buildings set stored=true,cell_x=null,cell_y=null,updated_at=now() where id=b.id;
        end if;
        if op in ('build','place_stored','move','rotate') then
            perform app.place_buildings(land.id,cfg,jsonb_build_array(cmd),op,price);
        end if;
    else perform app.reject('VALIDATION_FAILED');
    end if;
    if op in ('build','store','place_stored','move','rotate','save_layout') then
        -- Half-open ranges must touch on one axis and overlap on the other.
        with placed as (
            select t.type, c.item->>'requiresAdjacentBuilding' as required_type,
                int4range(cell_x,cell_x+(c.item->'footprint'->>(rotation%2))::int) as xs,
                int4range(cell_y,cell_y+(c.item->'footprint'->>(1-rotation%2))::int) as ys
            from public.buildings t join jsonb_array_elements(cfg->'catalog') as c(item) on c.item->>'type'=t.type
            where t.island_id=land.id and not t.stored
        )
        select a.required_type into missing_type from placed a
        where a.required_type is not null and not exists (
            select from placed d where d.type=a.required_type
                and ((a.xs -|- d.xs and a.ys && d.ys) or (a.ys -|- d.ys and a.xs && d.xs))
        ) limit 1;
        if found then perform app.reject('MISSING_PREREQUISITE',missing_type,price); end if;
    end if;
    if funds<price then perform app.reject('INSUFFICIENT_MATERIALS',null,price); end if;
    if price>0 then
        update public.wallets set balance=balance-price,updated_at=now() where student_id=u returning balance into funds;
        insert into public.ledger_entries(user_id,delta,balance_after,kind,ref,idempotency_key)
            values(u,-price,funds,op,jsonb_build_object('buildingId',b.id),k);
        entry:=jsonb_build_object('delta',-price,'kind',op);
    end if;
    update public.islands set island_version=island_version+1 where id=land.id;
    if op in ('build','upgrade') then
        insert into public.activity_events(class_id,student_id,kind,payload)
            values(cid,u,case op when 'build' then 'building_built' else 'building_upgraded' end,
                jsonb_build_object('type',b.type,'level',b.level));
        select rank into new_rank from public.v_region_islands where student_id=u;
        if new_rank<old_rank then
            insert into public.activity_events(class_id,student_id,kind,payload)
                values(cid,u,'rank_up',jsonb_build_object('rank',new_rank));
        end if;
    end if;
    result:=jsonb_build_object('island',public.get_island(u),'balance',funds,'ledgerEntry',entry);
    insert into public.command_log(user_id,idempotency_key,endpoint,request_hash,response)
        values(u,k,'island_command',digest,result);
    return result;
exception when invalid_text_representation or numeric_value_out_of_range then
    perform app.reject('VALIDATION_FAILED');
end;
$$;
revoke execute on function public.island_command(jsonb) from public,anon,authenticated;
grant execute on function public.island_command(jsonb) to authenticated;
