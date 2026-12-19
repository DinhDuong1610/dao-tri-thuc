begin;
create extension if not exists pgtap with schema extensions;
set local search_path=public,extensions;
select no_plan();
select ok(not has_function_privilege('anon',fn,'execute') and has_function_privilege('authenticated',fn,'execute'),fn)
from unnest(array['public.get_island(uuid)','public.get_region_snapshot(bigint)','public.get_wallet(int)',
    'public.get_missions()','public.island_command(jsonb)','public.contest_open(jsonb)',
    'public.contest_close(jsonb)','public.get_contest_board(uuid)']) fn;
select ok(not has_function_privilege('authenticated',fn,'execute'),fn||' private')
from unnest(array['app.contest_scores(uuid)','app.contest_tick()','app.finalize_contest(uuid,boolean)',
    'app.teacher_contest(jsonb,text)','app.place_buildings(uuid,jsonb,jsonb,text,int)']) fn;

create function pg_temp.uid(label text) returns uuid language sql immutable as $$select md5(label)::uuid$$;
create function pg_temp.login(label text) returns void language sql as $$
    select set_config('request.jwt.claim.sub',pg_temp.uid(label)::text,true)
$$;
insert into auth.users(id) select pg_temp.uid(n) from unnest(array['teacher','other','me','peer','outsider']) n;
insert into teachers(id,display_name) values(pg_temp.uid('teacher'),'Teacher'),(pg_temp.uid('other'),'Other');
insert into classes(id,teacher_id,name,slug) values
    (pg_temp.uid('A'),pg_temp.uid('teacher'),'A','a'),(pg_temp.uid('B'),pg_temp.uid('other'),'B','b');
insert into regions(class_id,name) select id,name from classes where slug in ('a','b');
insert into students(id,class_id,username,display_name,region_slot) values
    (pg_temp.uid('me'),pg_temp.uid('A'),'me','Me',1),(pg_temp.uid('peer'),pg_temp.uid('A'),'peer','Peer',2),
    (pg_temp.uid('outsider'),pg_temp.uid('B'),'outsider','Outsider',1);
insert into wallets(student_id,balance) select id,0 from students;
insert into islands(student_id,id,island_version) select id,id,0 from students;
insert into buildings(island_id,type,level,cell_x,cell_y,invested,is_starting)
    select pg_temp.uid('me'),s->>'type',(s->>'level')::int,(s#>>'{cell,0}')::int,(s#>>'{cell,1}')::int,0,true
    from app_config,jsonb_array_elements(value->'starting') s where key='island.catalog';
insert into buildings(island_id,type,level,cell_x,cell_y,invested)
    values(pg_temp.uid('peer'),'tree',1,2,2,10);

-- The damage steps are fixture inputs from the EF, never client commands.
-- vectors_test.ts verifies both quotes against the real repair allocator.
create function pg_temp.costs() returns setof text language plpgsql as $$
declare
    vectors jsonb:=$costs${
  "schemaVersion": 1,
  "configVersion": "0.3.1",
  "combatConfigVersion": "1.2.1",
  "initial": {"buildings":"island.starting","idField":"type","balance":690,"version":0},
  "steps": [
    {"expectedVersion":0,"command":{"kind":"build","id":"dock_grand","type":"dock_grand","cell":[8,2],"rotation":0},"expected":{"cost":90,"balance":690,"score":0,"version":0,"error":"MISSING_PREREQUISITE","reason":"dock"}},
    {"expectedVersion":0,"command":{"kind":"build","id":"library","type":"library","cell":[12,3],"rotation":0},"expected":{"cost":70,"balance":620,"score":70,"version":1,"error":null,"reason":null}},
    {"expectedVersion":1,"command":{"kind":"build","id":"second","type":"library","cell":[12,6],"rotation":0},"expected":{"cost":0,"balance":620,"score":70,"version":1,"error":"LIMIT_REACHED","reason":null}},
    {"expectedVersion":1,"command":{"kind":"upgrade","buildingId":"library"},"expected":{"cost":60,"balance":560,"score":130,"version":2,"error":null,"reason":null}},
    {"expectedVersion":2,"command":{"kind":"store","buildingId":"library"},"expected":{"cost":0,"balance":560,"score":130,"version":3,"error":null,"reason":null}},
    {"expectedVersion":3,"command":{"kind":"build","id":"crate","type":"crate","cell":[-1,4],"rotation":0},"expected":{"cost":5,"balance":560,"score":130,"version":3,"error":"INVALID_PLACEMENT","reason":"out_of_bounds"}},
    {"expectedVersion":3,"command":{"kind":"build","id":"crate","type":"crate","cell":[3,3],"rotation":0},"expected":{"cost":5,"balance":560,"score":130,"version":3,"error":"INVALID_PLACEMENT","reason":"blocked_cell"}},
    {"expectedVersion":3,"command":{"kind":"build","id":"crate","type":"crate","cell":[4,5],"rotation":0},"expected":{"cost":5,"balance":560,"score":130,"version":3,"error":"INVALID_PLACEMENT","reason":"blocked_cell"}},
    {"expectedVersion":3,"command":{"kind":"build","id":"crate","type":"crate","cell":[0,6],"rotation":0},"expected":{"cost":5,"balance":560,"score":130,"version":3,"error":"INVALID_PLACEMENT","reason":"blocked_cell"}},
    {"expectedVersion":3,"command":{"kind":"build","id":"crate","type":"crate","cell":[7,7],"rotation":0},"expected":{"cost":5,"balance":560,"score":130,"version":3,"error":"INVALID_PLACEMENT","reason":"blocked_cell"}},
    {"expectedVersion":3,"command":{"kind":"build","id":"crate","type":"crate","cell":[3,7],"rotation":0},"expected":{"cost":5,"balance":560,"score":130,"version":3,"error":"INVALID_PLACEMENT","reason":"overlap"}},
    {"expectedVersion":3,"command":{"kind":"build","id":"dock","type":"dock","cell":[5,5],"rotation":0},"expected":{"cost":80,"balance":560,"score":130,"version":3,"error":"INVALID_PLACEMENT","reason":"not_edge"}},
    {"expectedVersion":3,"command":{"kind":"build","id":"workshop","type":"workshop","cell":[12,3],"rotation":0},"expected":{"cost":60,"balance":500,"score":190,"version":4,"error":null,"reason":null}},
    {"expectedVersion":4,"command":{"kind":"build","id":"second","type":"workshop","cell":[12,6],"rotation":0},"expected":{"cost":0,"balance":500,"score":190,"version":4,"error":"LIMIT_REACHED","reason":null}},
    {"expectedVersion":4,"command":{"kind":"upgrade","buildingId":"workshop"},"expected":{"cost":30,"balance":470,"score":220,"version":5,"error":null,"reason":null}},
    {"expectedVersion":5,"command":{"kind":"upgrade","buildingId":"workshop"},"expected":{"cost":80,"balance":470,"score":220,"version":5,"error":"LEVEL_CAP","reason":null}},
    {"expectedVersion":5,"command":{"kind":"upgrade","buildingId":"town_hall"},"expected":{"cost":120,"balance":350,"score":340,"version":6,"error":null,"reason":null}},
    {"expectedVersion":6,"command":{"kind":"upgrade","buildingId":"workshop"},"expected":{"cost":80,"balance":270,"score":420,"version":7,"error":null,"reason":null}},
    {"expectedVersion":7,"command":{"kind":"upgrade","buildingId":"workshop"},"expected":{"cost":0,"balance":270,"score":420,"version":7,"error":"MAX_LEVEL","reason":null}},
    {"expectedVersion":7,"command":{"kind":"store","buildingId":"storage"},"expected":{"cost":0,"balance":270,"score":420,"version":7,"error":"NOT_STORABLE","reason":null}},
    {"expectedVersion":7,"command":{"kind":"repair","buildingId":"storage"},"expected":{"cost":0,"balance":270,"score":420,"version":7,"error":"NOT_DAMAGED","reason":null}},
    {"expectedVersion":7,"command":{"kind":"damage","lowestHp":{"town_hall":60,"storage":65,"barracks":37,"workshop":0}},"expected":{"cost":0,"balance":270,"score":420,"version":7,"error":null,"reason":null}},
    {"expectedVersion":7,"command":{"kind":"upgrade","buildingId":"barracks"},"expected":{"cost":0,"balance":270,"score":420,"version":7,"error":"REPAIR_REQUIRED","reason":null}},
    {"expectedVersion":7,"command":{"kind":"repair","buildingId":"workshop"},"expected":{"cost":18,"balance":252,"score":420,"version":8,"error":null,"reason":null}},
    {"expectedVersion":8,"command":{"kind":"repair","buildingId":"barracks"},"expected":{"cost":2,"balance":250,"score":420,"version":9,"error":null,"reason":null}},
    {"expectedVersion":9,"command":{"kind":"upgrade","buildingId":"barracks"},"expected":{"cost":70,"balance":180,"score":490,"version":10,"error":null,"reason":null}},
    {"expectedVersion":10,"command":{"kind":"upgrade","buildingId":"town_hall"},"expected":{"cost":200,"balance":180,"score":490,"version":10,"error":"INSUFFICIENT_MATERIALS","reason":null}},
    {"expectedVersion":10,"command":{"kind":"build","id":"dock","type":"dock","cell":[8,0],"rotation":1},"expected":{"cost":80,"balance":100,"score":570,"version":11,"error":null,"reason":null}},
    {"expectedVersion":11,"command":{"kind":"build","id":"dock_grand","type":"dock_grand","cell":[9,0],"rotation":0},"expected":{"cost":90,"balance":100,"score":570,"version":11,"error":"INVALID_PLACEMENT","reason":"blocked_cell"}},
    {"expectedVersion":11,"command":{"kind":"build","id":"dock_grand","type":"dock_grand","cell":[9,2],"rotation":0},"expected":{"cost":90,"balance":100,"score":570,"version":11,"error":"MISSING_PREREQUISITE","reason":"dock"}},
    {"expectedVersion":11,"command":{"kind":"store","buildingId":"dock"},"expected":{"cost":0,"balance":100,"score":570,"version":12,"error":null,"reason":null}},
    {"expectedVersion":12,"command":{"kind":"build","id":"dock_grand","type":"dock_grand","cell":[8,2],"rotation":0},"expected":{"cost":90,"balance":100,"score":570,"version":12,"error":"MISSING_PREREQUISITE","reason":"dock"}},
    {"expectedVersion":12,"command":{"kind":"place_stored","buildingId":"dock","cell":[8,0],"rotation":1},"expected":{"cost":0,"balance":100,"score":570,"version":13,"error":null,"reason":null}},
    {"expectedVersion":13,"command":{"kind":"build","id":"dock_grand","type":"dock_grand","cell":[8,2],"rotation":0},"expected":{"cost":90,"balance":10,"score":660,"version":14,"error":null,"reason":null}},
    {"expectedVersion":14,"command":{"kind":"build","id":"house","type":"house","cell":[5,6],"rotation":0},"expected":{"cost":25,"balance":10,"score":660,"version":14,"error":"INSUFFICIENT_MATERIALS","reason":null}},
    {"expectedVersion":14,"command":{"kind":"damage","lowestHp":{"town_hall":0,"storage":65,"barracks":100,"workshop":130,"dock":55,"dock_grand":55}},"expected":{"cost":0,"balance":10,"score":660,"version":14,"error":null,"reason":null}},
    {"expectedVersion":14,"command":{"kind":"repair","buildingId":"town_hall"},"expected":{"cost":18,"balance":10,"score":660,"version":14,"error":"INSUFFICIENT_MATERIALS","reason":null}},
    {"expectedVersion":14,"command":{"kind":"upgrade","buildingId":"town_hall"},"expected":{"cost":0,"balance":10,"score":660,"version":14,"error":"REPAIR_REQUIRED","reason":null}},
    {"expectedVersion":0,"command":{"kind":"upgrade","buildingId":"storage"},"expected":{"cost":0,"balance":10,"score":660,"version":14,"error":"VERSION_CONFLICT","reason":null}}
  ]
}$costs$;
    u uuid:=pg_temp.uid('me'); step jsonb; cmd jsonb; req jsonb; resp jsonb; actual jsonb;
    code text; detail text; price int; reason text; n int:=0;
begin
    perform pg_temp.login('me');
    update wallets set balance=(vectors#>>'{initial,balance}')::int where student_id=u;
    for step in select * from jsonb_array_elements(vectors->'steps') loop
        n:=n+1; cmd:=step->'command'; code:=null; reason:=null; price:=0;
        -- Keep the shared cost vector intact. Translate its pre-D-33 dock pair one cell inland.
        if coalesce(cmd->>'id',cmd->>'buildingId')='dock' and cmd->'cell'='[8,0]'::jsonb then
            cmd:=jsonb_set(cmd,'{cell,1}','1');
        elsif cmd->>'id'='dock_grand' and cmd#>>'{cell,1}'='2' then
            cmd:=jsonb_set(cmd,'{cell,1}','3');
        end if;
        if cmd->>'kind'='damage' then
            update buildings set status=case when (cmd->'lowestHp'->>type)::int=0 then 'ruined' else 'damaged' end,
                repair_cost=case type when 'barracks' then 2 else 18 end
                where island_id=u and (cmd->'lowestHp'->>type)::int in (0,37);
        else
            if cmd?'buildingId' then
                cmd:=cmd||jsonb_build_object('buildingId',(select id from buildings
                    where island_id=u and type=cmd->>'buildingId'));
            end if;
            req:=jsonb_build_object('idempotencyKey',gen_random_uuid(),'expectedVersion',step->'expectedVersion',
                'command',cmd-'id');
            begin
                resp:=island_command(req);
                price:=coalesce(-(resp#>>'{ledgerEntry,delta}')::int,0);
                return next is(island_command(req),resp,'replay step '||n);
                return next throws_ok(format('select island_command(%L)',req||'{"changed":true}'::jsonb),
                    'P0001','IDEMPOTENCY_MISMATCH','reject changed replay');
            exception when sqlstate 'P0001' then
                get stacked diagnostics code=message_text,detail=pg_exception_detail;
                reason:=detail::jsonb->>'reason'; price:=(detail::jsonb->>'cost')::int;
            end;
        end if;
        actual:=jsonb_build_object('balance',get_wallet(0)->'balance','score',get_island(u)->'buildScore',
            'version',get_island(u)->'layoutVersion','error',code,'reason',reason,'cost',price);
        return next is(actual,step->'expected','costs step '||n||' '||(cmd->>'kind'));
    end loop;
end;
$$;
select * from pg_temp.costs();
select is((select count(*) from ledger_entries),11::bigint,'no duplicate charges');
select is((select count(*) from activity_events where kind='rank_up'),1::bigint,'overtake once');
select is((select status from buildings where type='town_hall'),'ruined','insufficient repair rolled back');
select is((select min(balance_after) from ledger_entries),10,'never negative');
select is((select count(*) from activity_events where kind in ('building_built','building_upgraded')),
    9::bigint,'failed and replayed purchases publish nothing');

create function pg_temp.act(cmd jsonb) returns jsonb language sql as $$
    select island_command(jsonb_build_object('command',cmd,'expectedVersion',get_island(auth.uid())->'layoutVersion',
        'idempotencyKey',gen_random_uuid()))
$$;
create function pg_temp.edit(op text,t text,extra jsonb default '{}') returns jsonb language sql as $$
    select pg_temp.act(jsonb_build_object('kind',op,'buildingId',(select id from v_region_buildings
        where student_id=auth.uid() and type=t))||extra)
$$;
set local role authenticated;
select pg_temp.login('me');
select throws_ok(format('select pg_temp.act(%L)',
    jsonb_build_object('kind','build','type','crate','cell',cell,'rotation',0)),
    'P0001','INVALID_PLACEMENT','reserved entry or rally '||cell::text)
from jsonb_array_elements('[[0,3],[8,0],[19,13],[6,3],[10,9],[17,7]]') cell;
select is(pg_temp.edit('store','workshop')#>>'{island,buildScore}','660','storage retains score');
select ok((select stored and cell_x is null from buildings where type='workshop'),'stored off map');
select is(pg_temp.edit('place_stored','workshop','{"cell":[12,3],"rotation":0}')->>'balance','10','place free');
select is(pg_temp.edit('move','workshop','{"cell":[12,4]}')->>'balance','10','move free');
select is(pg_temp.edit('rotate','storage','{"rotation":1}')->>'balance','10','rotate free');
select throws_ok($$select pg_temp.edit('rotate','storage','{"rotation":4}')$$,'P0001','INVALID_LAYOUT','bad rotation');
select throws_ok($$select pg_temp.edit('move','storage','{"cell":[2,null]}')$$,'P0001','INVALID_LAYOUT','bad cell');
select throws_ok($$select pg_temp.edit('move','town_hall','{"cell":[5,6]}')$$,'P0001','NOT_MOVABLE','fixed hall');
select throws_ok($$select pg_temp.edit('move','barracks','{"cell":[0,1]}')$$,'P0001','INVALID_PLACEMENT','no wall move');
select throws_ok($$select pg_temp.edit('place_stored','storage','{}')$$,'P0001','NOT_STORED','already placed');
select throws_ok($$select pg_temp.act('{"kind":"save_layout","placements":[]}')$$,'P0001','INVALID_LAYOUT','partial');
select is(pg_temp.act(jsonb_build_object('kind','save_layout','placements',(select jsonb_agg(
    jsonb_build_object('buildingId',id,'cell',array[cell_x,cell_y],'rotation',rotation)) from buildings
    where not stored)))#>>'{island,layoutVersion}','19','whole layout');
select throws_ok($$select pg_temp.act('{"kind":"rename","name":"x"}')$$,'P0001','NAME_REJECTED','too short');
select throws_ok($$select pg_temp.act('{"kind":"rename","name":" A d MIN "}')$$,'P0001','NAME_REJECTED','blocked');
select is(pg_temp.act('{"kind":"rename","name":"  Đa\u0309o  "}')#>>'{island,name}','Đảo','NFC');
select throws_ok($$select pg_temp.act('{"kind":"rename","name":"New"}')$$,'P0001','NAME_ALREADY_SET','only once');
select is(jsonb_array_length(get_wallet(2)->'entries'),2,'history limit');
select is(get_region_snapshot(0)#>>'{islands,0,online}','true','heartbeat');
select is(get_region_snapshot(0)#>>'{me,rank}','1','rank');
select is(jsonb_array_length(get_region_snapshot(0)->'islands'),2,'class only');
select is(get_region_snapshot((select max(id) from activity_events))->'events','[]'::jsonb,'exclusive cursor');
select is(jsonb_array_length(get_region_snapshot((select max(id)-1 from activity_events))->'events'),1,'new event only');
select is((get_island(auth.uid())->>'balance')::int,(get_wallet(0)->>'balance')::int,'owner sees balance');
select is(get_island(auth.uid())->>'name',(select name from islands where student_id=auth.uid()),'owner sees raw name');
select pg_temp.login('peer');
select ok(not get_island(pg_temp.uid('me'))?'balance','peer sees no funds');
select throws_ok($$select pg_temp.act(jsonb_build_object('kind','repair','buildingId',
    (select id from v_region_buildings where type='town_hall')))$$,'P0001','INVALID_BUILDING','cannot edit peer');
select pg_temp.login('outsider');
select throws_ok($$select get_island(pg_temp.uid('me'))$$,'P0001','FORBIDDEN','cross class');
select pg_temp.login('teacher');
select throws_ok('select get_wallet(2)','P0001','FORBIDDEN','no student wallet');
select throws_ok('select get_missions()','P0001','FORBIDDEN','no student missions');
select throws_ok('select get_region_snapshot(0)','P0001','FORBIDDEN','no heartbeat');
select throws_ok($$select island_command('{}')$$,'P0001','FORBIDDEN','no student island');
reset role;
insert into buildings(island_id,type,level,cell_x,cell_y,invested,is_starting)
    values(pg_temp.uid('peer'),'town_hall',1,21,6,0,true);
set local role authenticated;
select pg_temp.login('peer');
select throws_ok($$select pg_temp.act('{"kind":"build","type":"library","cell":[12,3],"rotation":0}')$$,
    'P0001','LEVEL_CAP','library needs a level two hall');
select throws_ok($$select pg_temp.act('{"kind":"build","type":"forge","cell":[12,3],"rotation":0}')$$,
    'P0001','LEVEL_CAP','forge needs a level two hall');
reset role;

set local role authenticated;
select pg_temp.login('me');
select throws_ok($$select pg_temp.edit('store','dock')$$,'P0001','MISSING_PREREQUISITE','cannot orphan grand dock');
select throws_ok($$select pg_temp.edit('move','dock_grand','{"cell":[9,3]}')$$,
    'P0001','MISSING_PREREQUISITE','diagonal contact is insufficient');
select is(pg_temp.edit('store','dock_grand')->>'balance','10','store grand dock first');
select is(pg_temp.edit('move','dock','{"cell":[19,11],"rotation":1}')->>'balance',
    '10','north dock footprint touches landing without covering it');
select is(pg_temp.edit('move','dock','{"cell":[8,1],"rotation":1}')->>'balance','10','return to south shore');
select is(pg_temp.edit('place_stored','dock_grand','{"cell":[8,3],"rotation":1}')->>'balance',
    '10','rotated grand dock touches the inland end of the dock');
reset role;
update students set status='locked' where username='me';
set local role authenticated;
select pg_temp.login('me');
select throws_ok('select get_missions()','P0001','FORBIDDEN','locked account');
reset role;
select * from finish();
rollback;
