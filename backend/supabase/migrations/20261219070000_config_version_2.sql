-- T-437 (D-33) raised content/config/combat.json to 2.0.0; clients compare this value.
update public.app_config set value = '"2.0.0"' where key = 'config_version';
