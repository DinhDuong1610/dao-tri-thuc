-- D-33, combat 2.0.0. Merge the entry and rally cells with the existing corridor and pad mask.
update public.app_config
set value = value || jsonb_build_object(
    'landings', '[[8,0],[19,13]]'::jsonb,
    'blocked', (select jsonb_agg(distinct cell order by cell)
        from jsonb_array_elements(value->'blocked' ||
            '[[0,3],[8,0],[19,13],[6,3],[10,9],[17,7]]'::jsonb) cell)),
    updated_at = now()
where key = 'island.catalog';

-- Validate the final layout so a single save can swap two buildings.
create or replace function app.check_layout(land uuid, cfg jsonb, changed uuid[], price int)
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
        if b.edge_only and b.cell_x not in (0,cols-b.w) and b.cell_y not in (0,rows_n-b.h)
            and not exists (
                select from jsonb_array_elements(cfg->'landings') gap
                where abs((gap->>0)::int - greatest(b.cell_x, least(b.cell_x+b.w-1,(gap->>0)::int)))
                    + abs((gap->>1)::int - greatest(b.cell_y, least(b.cell_y+b.h-1,(gap->>1)::int))) = 1
            ) then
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

revoke execute on function app.check_layout(uuid,jsonb,uuid[],int) from public,anon,authenticated;
