-- Reviewed migration candidate; not applied to Seoul yet.
-- Group role only, no password or login. Provision a dedicated external login separately.
begin;
create role dravio_game_worker nologin nosuperuser nocreatedb nocreaterole noinherit noreplication nobypassrls;
grant usage on schema dravio_private to dravio_game_worker;
grant select,insert,update on dravio_private.server_account_state to dravio_game_worker;
create policy dravio_worker_read on dravio_private.server_account_state for select to dravio_game_worker using (true);
create policy dravio_worker_create on dravio_private.server_account_state for insert to dravio_game_worker with check (true);
create policy dravio_worker_update on dravio_private.server_account_state for update to dravio_game_worker using (true) with check (true);
grant execute on function dravio_private.server_record_read(uuid),dravio_private.server_record_create(uuid,jsonb),dravio_private.server_record_cas(uuid,bigint,jsonb) to dravio_game_worker;
-- The worker can access all pilot records, but not Auth, O01 or O02a data via these grants.
-- No DELETE, no privileges granted to anon/authenticated. Never grant membership to client roles.
commit;
