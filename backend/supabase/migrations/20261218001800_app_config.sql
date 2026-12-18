-- Keep game_context and the startup RPC aligned with the deployed combat bundle.
insert into public.app_config(key, value) values ('config_version', '"1.2.1"')
on conflict (key) do nothing;

create function public.get_app_config() returns jsonb
language sql stable security definer set search_path = '' as $$
    select jsonb_build_object(
        'minClientVersion', coalesce((select value from public.app_config
            where key = 'min_client_version' and jsonb_typeof(value) = 'string'), '"0.1.0"'),
        'configVersion', coalesce((select value from public.app_config
            where key = 'config_version' and jsonb_typeof(value) = 'string'), '"1.2.1"'),
        'serverTime', now(),
        'pollIntervalSeconds', 4
    )
$$;
revoke execute on function public.get_app_config() from public, anon, authenticated;
grant execute on function public.get_app_config() to anon, authenticated;
