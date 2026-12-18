begin;
create extension if not exists pgtap with schema extensions;
set local search_path = public, extensions;
select plan(4);

delete from public.app_config where key in ('min_client_version', 'config_version');
insert into public.app_config(key, value) values ('private_test_setting', '42');
set local role anon;
select is(public.get_app_config(), jsonb_build_object('minClientVersion','0.1.0',
    'configVersion','1.2.1','serverTime',now(),'pollIntervalSeconds',4), 'anon receives only startup defaults');
select throws_ok('select * from public.app_config', '42501', null, 'anon cannot read settings');
reset role;

insert into public.app_config(key, value) values ('min_client_version','"0.2.0"'), ('config_version','"2.0.0"');
set local role authenticated;
select is(public.get_app_config(), jsonb_build_object('minClientVersion','0.2.0',
    'configVersion','2.0.0','serverTime',now(),'pollIntervalSeconds',4), 'authenticated gets configured versions');
select throws_ok('select * from public.app_config', '42501', null, 'authenticated cannot read settings');
reset role;
select * from finish();
rollback;
