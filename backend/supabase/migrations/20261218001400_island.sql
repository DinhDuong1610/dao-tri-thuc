-- Validate the final layout so a single save can swap two buildings.
create function app.check_layout(land uuid, cfg jsonb, changed uuid[], price int)
returns void language plpgsql set search_path = '' as $$
declare
    b record; x int; y int; occupied int[]:='{}'; tile int;
    cols int:=(cfg#>>'{grid,cols}')::int; rows_n int:=(cfg#>>'{grid,rows}')::int;
begin
    for b in select t.*, (spec->'footprint'->>(rotation%2))::int w,
        (spec->'footprint'->>(1-rotation%2))::int h, (spec->>'edgeOnly')::boolean edge_only
        from public.buildings t join jsonb_array_elements(cfg->'catalog') spec on spec->>'type'=t.type
        where island_id=land and not stored order by t.id
    loop
        if b.cell_x<0 or b.cell_y<0 or b.cell_x>cols-b.w or b.cell_y>rows_n-b.h then
            perform app.reject('INVALID_PLACEMENT','out_of_bounds',price);
        end if;
        if b.edge_only and b.cell_x not in (0,cols-b.w) and b.cell_y not in (0,rows_n-b.h) then
            perform app.reject('INVALID_PLACEMENT','not_edge',price);
        end if;
        for x in b.cell_x..b.cell_x+b.w-1 loop
            for y in b.cell_y..b.cell_y+b.h-1 loop
                -- Existing starting barracks intersects the wall. Never allow moving onto it.
                if b.id=any(changed) and exists(select from jsonb_array_elements(cfg->'blocked') cell
                    where cell=to_jsonb(array[x,y])) then
                    perform app.reject('INVALID_PLACEMENT','blocked_cell',price);
                end if;
                tile:=y*cols+x;
                if tile=any(occupied) then perform app.reject('INVALID_PLACEMENT','overlap',price); end if;
                occupied:=array_append(occupied,tile);
            end loop;
        end loop;
    end loop;
end;
$$;

create function app.place_buildings(land uuid, cfg jsonb, placements jsonb, op text, price int)
returns void language plpgsql set search_path = '' as $$
declare
    item jsonb; b public.buildings; x int; y int; rot int; seen uuid[]:='{}'; changed uuid[]:='{}';
begin
    if jsonb_typeof(placements) is distinct from 'array' then perform app.reject('INVALID_LAYOUT'); end if;
    if op='save_layout' and jsonb_array_length(placements)<>(
        select count(*) from public.buildings where island_id=land and not stored
    ) then perform app.reject('INVALID_LAYOUT'); end if;
    for item in select * from jsonb_array_elements(placements) loop
        select * into b from public.buildings where island_id=land and id::text=item->>'buildingId';
        if not found or b.id=any(seen) or (op='save_layout' and b.stored) then
            perform app.reject('INVALID_LAYOUT');
        end if;
        seen:=array_append(seen,b.id);
        if op='place_stored' and not b.stored then perform app.reject('NOT_STORED'); end if;
        if op in ('move','rotate') and b.stored then perform app.reject('INVALID_BUILDING'); end if;
        if op='rotate' then item:=item||jsonb_build_object('cell',array[b.cell_x,b.cell_y]); end if;
        if op='move' then item:=item||jsonb_build_object('rotation',b.rotation); end if;
        if jsonb_typeof(item->'cell') is distinct from 'array' or
            jsonb_typeof(item->'rotation') is distinct from 'number' or item->>'rotation' !~ '^[0-3]$' then
            perform app.reject('INVALID_LAYOUT');
        end if;
        if jsonb_array_length(item->'cell')<>2 or jsonb_typeof(item#>'{cell,0}') is distinct from 'number'
            or jsonb_typeof(item#>'{cell,1}') is distinct from 'number'
            or item#>>'{cell,0}' !~ '^-?[0-9]+$' or item#>>'{cell,1}' !~ '^-?[0-9]+$' then
            perform app.reject('INVALID_LAYOUT');
        end if;
        x:=(item#>>'{cell,0}')::int; y:=(item#>>'{cell,1}')::int; rot:=(item->>'rotation')::int;
        if (x,y,rot) is distinct from (b.cell_x,b.cell_y,b.rotation) then
            if not exists(select from jsonb_array_elements(cfg->'catalog') t
                where t->>'type'=b.type and (t->>'movable')::boolean) then perform app.reject('NOT_MOVABLE'); end if;
            update public.buildings set cell_x=x,cell_y=y,rotation=rot,stored=false,updated_at=now() where id=b.id;
            changed:=array_append(changed,b.id);
        end if;
    end loop;
    perform app.check_layout(land,cfg,changed,price);
end;
$$;

create function app.island_name(raw_name text) returns text language plpgsql stable set search_path = '' as $$
declare
    cleaned text:=regexp_replace(normalize(raw_name,NFC),'^[[:space:]]+|[[:space:]]+$','','g');
    cfg jsonb:=(select value from public.app_config where key='island.catalog');
begin
    if cleaned is null or char_length(cleaned) not between 2 and 24 then
        perform app.reject('NAME_REJECTED','length');
    end if;
    if exists(select from jsonb_array_elements_text(cfg->'blockedWords') word
        where strpos(regexp_replace(lower(cleaned),'[[:space:]]','','g'),word)>0) then
        perform app.reject('NAME_REJECTED','blocked_word');
    end if;
    return cleaned;
end;
$$;

create function public.island_command(p jsonb) returns jsonb
language plpgsql security definer set search_path = '' as $$
declare
    u uuid:=auth.uid(); cid uuid; k uuid; prior public.command_log; digest text;
    land public.islands; b public.buildings; cfg jsonb; spec jsonb;
    cmd jsonb:=p->'command'; op text:=cmd->>'kind'; price int:=0; funds int;
    old_rank bigint; new_rank bigint; result jsonb; entry jsonb; name_in text;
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
revoke execute on function app.check_layout(uuid,jsonb,uuid[],int),app.place_buildings(uuid,jsonb,jsonb,text,int),
    app.island_name(text),public.island_command(jsonb) from public,anon,authenticated;
grant execute on function public.island_command(jsonb) to authenticated;
