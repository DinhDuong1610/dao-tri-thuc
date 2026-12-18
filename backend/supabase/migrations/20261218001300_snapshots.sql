-- Snapshot of island.json plus the standard map mask and name-blocklist.txt.
-- Checked against the source files by vectors_test.ts.
insert into public.app_config(key,value) values ('island.catalog',$catalog${"schemaVersion":1,"configVersion":"0.2.0","status":"pm-approved-2026-11-28; grid 24x14 pm-approved-2026-12-10","docs":"docs/design/GAME_RULES.md#6","grid":{"cols":24,"rows":14,"cellMm":2000},"buildingLevelCappedByTownHall":true,"name":{"minLength":2,"maxLength":24,"blocklistFile":"content/config/name-blocklist.txt","studentSetsOnce":true,"teacherCanEdit":true},"starting":[{"type":"town_hall","level":2,"cell":[21,6],"rotation":0},{"type":"barracks","level":1,"cell":[0,0],"rotation":0},{"type":"storage","level":1,"cell":[2,7],"rotation":0}],"catalog":[{"type":"town_hall","category":"essential","footprint":[2,2],"max":1,"movable":false,"storable":false,"startLevel":2,"levels":[{"level":3,"cost":120},{"level":4,"cost":200}]},{"type":"workshop","category":"combat","footprint":[2,2],"max":1,"movable":true,"storable":true,"levels":[{"level":1,"cost":60},{"level":2,"cost":30},{"level":3,"cost":80}],"effect":{"damagePctPerLevel":15,"appliesInContest":false}},{"type":"barracks","category":"essential","footprint":[2,2],"max":1,"movable":true,"storable":false,"startLevel":1,"levels":[{"level":2,"cost":70},{"level":3,"cost":120}]},{"type":"storage","category":"essential","footprint":[2,1],"max":1,"movable":true,"storable":false,"startLevel":1,"levels":[{"level":2,"cost":50},{"level":3,"cost":90}]},{"type":"dock","category":"prestige","footprint":[2,1],"max":1,"movable":true,"storable":true,"edgeOnly":true,"levels":[{"level":1,"cost":80}]},{"type":"watchtower","category":"prestige","footprint":[1,1],"max":2,"movable":true,"storable":true,"levels":[{"level":1,"cost":60}]},{"type":"house","category":"decor","footprint":[1,1],"max":3,"movable":true,"storable":true,"levels":[{"level":1,"cost":25}]},{"type":"crystal","category":"decor","footprint":[1,1],"max":3,"movable":true,"storable":true,"levels":[{"level":1,"cost":15}]},{"type":"tree","category":"decor","footprint":[1,1],"max":4,"movable":true,"storable":true,"levels":[{"level":1,"cost":10}]},{"type":"crate","category":"decor","footprint":[1,1],"max":6,"movable":true,"storable":true,"levels":[{"level":1,"cost":5}]}],"islandLevelThresholds":[0,100,250,450,700,1000],"blocked":[[0,0],[0,1],[0,2],[0,3],[0,4],[0,5],[0,6],[0,7],[0,8],[0,9],[0,10],[0,11],[0,12],[0,13],[1,0],[1,3],[1,13],[2,0],[2,3],[2,13],[3,0],[3,3],[3,13],[4,0],[4,3],[4,5],[4,13],[5,0],[5,3],[5,13],[6,0],[6,3],[6,13],[7,0],[7,4],[7,5],[7,6],[7,7],[7,8],[7,9],[7,13],[8,10],[8,13],[9,0],[9,8],[9,10],[9,13],[10,0],[10,10],[10,13],[11,0],[11,10],[11,12],[11,13],[12,0],[12,10],[12,13],[13,0],[13,10],[13,13],[14,0],[14,10],[14,13],[15,0],[15,8],[15,9],[15,13],[16,0],[16,7],[16,13],[17,0],[17,5],[17,7],[17,13],[18,0],[18,7],[18,9],[18,13],[19,0],[19,7],[20,0],[20,7],[20,13],[21,0],[21,7],[21,13],[22,0],[22,13],[23,0],[23,1],[23,2],[23,3],[23,4],[23,5],[23,6],[23,7],[23,8],[23,9],[23,10],[23,11],[23,12],[23,13]],"blockedWords":["admin","giaovien"]}$catalog$)
on conflict (key) do update set value=excluded.value,updated_at=now();

-- The identity is reserved before a BEFORE ROW trigger. Serialize publishers
-- per region until commit, replacing a late ID if another writer got ahead.
-- This also covers mission/contest events written by game_command.
create function app.order_activity() returns trigger language plpgsql security definer set search_path = '' as $$
begin
    perform from public.regions where class_id=new.class_id for update;
    if exists(select from public.activity_events where class_id=new.class_id and id>=new.id) then
        new.id:=nextval('public.activity_events_id_seq');
    end if;
    return new;
end;
$$;
revoke execute on function app.order_activity() from public,anon,authenticated;
create trigger order_activity before insert on public.activity_events
    for each row execute function app.order_activity();

create function app.reject(code text, reason text default null, cost int default 0)
returns void language plpgsql set search_path = '' as $$
begin
    raise exception using errcode='P0001', message=code,
        detail=jsonb_strip_nulls(jsonb_build_object('reason',reason,'cost',cost))::text;
end;
$$;

create function app.student_class() returns uuid language plpgsql stable set search_path = '' as $$
declare cid uuid;
begin
    if auth.uid() is null then perform app.reject('UNAUTHENTICATED'); end if;
    select s.class_id into cid from public.students s join public.classes c on c.id=s.class_id
        where s.id=auth.uid() and s.status='active' and c.archived_at is null;
    if not found then perform app.reject('FORBIDDEN'); end if;
    return cid;
end;
$$;

create function public.get_island(p_student_id uuid) returns jsonb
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
    return result;
end;
$$;

create function public.get_wallet(p_limit int) returns jsonb
language plpgsql stable security definer set search_path = '' as $$
begin
    perform app.student_class();
    if p_limit is null or p_limit<0 then perform app.reject('VALIDATION_FAILED'); end if;
    return (select jsonb_build_object('balance',balance,'entries',coalesce((
        select jsonb_agg(jsonb_build_object('delta',delta,'kind',kind,'balanceAfter',balance_after,
            'at',created_at) order by id desc)
        from (select * from public.ledger_entries where user_id=auth.uid() order by id desc limit p_limit) e
    ),'[]')) from public.wallets where student_id=auth.uid());
end;
$$;

create function app.live_state(c public.contests) returns text language sql stable set search_path = '' as $$
    select case when c.state='open' and c.closes_at<=now() then 'closed' else c.state end
$$;

create function public.get_missions() returns jsonb
language plpgsql stable security definer set search_path = '' as $$
declare cid uuid:=app.student_class(); u uuid:=auth.uid(); remaining int;
begin
    select 3-count(*) into remaining from public.practice_claims p join public.classes t on t.id=cid
        where p.student_id=u and p.service_day=(now() at time zone t.timezone)::date;
    return jsonb_build_object('items',coalesce((select jsonb_agg(jsonb_build_object(
        'assignmentId',j.id,'kind',j.kind,'title',j.title,'dueAt',j.due_at,
        'learningRewardClaimed',claims.learned,'combatRewardClaimed',claims.won,
        'activeAttemptId',a.active_id,'practiceAvailable',j.kind='mission' and claims.learned,
        'practiceRewardsLeftToday',remaining,'contest',case when c.id is not null then
        jsonb_build_object('contestId',c.id,'state',app.live_state(c),'closesAt',c.closes_at,
            'scored',a.played,'makeupAvailable',c.state='finalized' and not a.played and not a.made_up) end)
        order by j.created_at,j.id)
        from public.assignments j join public.set_versions v on v.id=j.set_version_id
        join public.question_sets q on q.id=v.set_id left join public.contests c on c.assignment_id=j.id
        cross join lateral (select count(*) filter(where condition='learning')>0 learned,
            count(*) filter(where condition='combat')>0 won from public.reward_claims
            where student_id=u and reward_scope_id=q.reward_scope_id) claims
        cross join lateral (select count(*) filter(where mode='contest')>0 played,
            count(*) filter(where mode='makeup' and learning_passed)>0 made_up,
            max(id::text) filter(where state='active' and last_write>now()-interval '12 hours'
                and (mode<>'contest' or app.live_state(c)='open')) active_id
            from public.attempts where student_id=u and assignment_id=j.id) a
        where j.class_id=cid and j.archived_at is null and (j.kind='mission' or c.state<>'draft')),'[]'));
end;
$$;

create function public.get_region_snapshot(p_since_event_id bigint) returns jsonb
language plpgsql security definer set search_path = '' as $$
declare cid uuid:=app.student_class(); u uuid:=auth.uid(); result jsonb;
begin
    update public.students set last_seen_at=now() where id=u and status='active' and class_id=cid;
    if not found then perform app.reject('FORBIDDEN'); end if;
    with members as materialized (select * from public.v_region_islands where class_id=cid)
    select jsonb_build_object('region',jsonb_build_object('id',r.id,'name',r.name),'serverTime',now(),
        'me',jsonb_build_object('studentId',u,'rank',m.rank,'buildScore',m.build_score,'balance',w.balance),
        'islands',(select jsonb_agg(jsonb_build_object('studentId',student_id,'slot',slot,
            'displayName',display_name,'islandName',island_name,'islandLevel',island_level,
            'buildScore',build_score,'rank',rank,'missionsCompleted',missions_completed,
            'contestsCompleted',contests_completed,'badges',badges,'online',online)
            order by rank,display_name collate "C",student_id) from members),
        'activeContest',(select jsonb_build_object('contestId',c.id,'assignmentId',j.id,'title',j.title,
            'state',c.state,'closesAt',c.closes_at,'myAttemptState',case when a.id is null then 'none'
            when a.state='active' then 'active' else 'completed' end)
            from public.assignments j join public.contests c on c.assignment_id=j.id
            left join public.attempts a on a.assignment_id=j.id and a.student_id=u and a.mode='contest'
            where j.class_id=cid and j.archived_at is null and app.live_state(c) in ('scheduled','open')
            order by (c.state='open') desc,c.closes_at,j.created_at,c.id limit 1),
        'events',coalesce((select jsonb_agg(jsonb_build_object('id',e.id,'kind',e.kind,'studentId',e.student_id,
            'displayName',s.display_name,'payload',e.payload,'at',e.created_at) order by e.id)
            from (select * from public.activity_events where class_id=cid and id>coalesce(p_since_event_id,0)
                order by case when coalesce(p_since_event_id,0)=0 then -id else id end limit 30) e
            join members s on s.student_id=e.student_id),'[]'))
        into result from public.regions r join members m on m.student_id=u
        join public.wallets w on w.student_id=u where r.class_id=cid;
    if not found then perform app.reject('NOT_FOUND'); end if;
    return result;
end;
$$;

revoke execute on function app.reject(text,text,int),app.student_class(),app.live_state(public.contests),
    public.get_island(uuid),public.get_wallet(int),public.get_missions(),public.get_region_snapshot(bigint)
    from public,anon,authenticated;
grant execute on function public.get_island(uuid),public.get_wallet(int),public.get_missions(),
    public.get_region_snapshot(bigint) to authenticated;
