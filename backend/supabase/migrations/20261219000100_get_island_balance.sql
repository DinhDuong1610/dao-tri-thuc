-- get_island: the owner gets balance and the raw island name (null until named); classmates keep the display name.
create or replace function public.get_island(p_student_id uuid) returns jsonb
language plpgsql stable security definer set search_path = '' as $$
declare cid uuid:=app.student_class(); result jsonb;
begin
    select jsonb_build_object('islandId',i.id,'studentId',r.student_id,'name',r.island_name,
        'layoutVersion',i.island_version,'islandLevel',r.island_level,'buildScore',r.build_score,
        'buildings',coalesce((select jsonb_agg(jsonb_build_object('id',b.id,'type',b.type,'level',b.level,
            'cell',case when not b.stored then array[b.cell_x,b.cell_y] end,'rotation',b.rotation,
            'stored',b.stored,'status',b.status,'repairCost',b.repair_cost) order by b.id)
            from public.v_region_buildings b where b.island_id=i.id),'[]'),
        'badges',coalesce((select jsonb_agg(jsonb_build_object('contestId',contest_id,'tier',tier)
            order by awarded_at,id) from public.badges where student_id=p_student_id),'[]'))
    into result from public.v_region_islands r join public.islands i on i.student_id=r.student_id
    where r.class_id=cid and r.student_id=p_student_id;
    if not found then perform app.reject('FORBIDDEN'); end if;
    -- API_CONTRACT §4: the owner also sees the balance; classmates do not.
    if p_student_id = auth.uid() then
        -- Owner: raw name (null until named, so the client shows the naming screen) and balance.
        result := result || jsonb_build_object(
            'name', (select i.name from public.islands i where i.student_id = p_student_id),
            'balance', coalesce((select w.balance from public.wallets w where w.student_id = p_student_id), 0));
    end if;
    return result;
end;
$$;
