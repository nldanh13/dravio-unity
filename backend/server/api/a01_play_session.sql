-- A01/A02, after o02_worker_role.sql. Private, worker-only, no client RPC.
begin;
create table dravio_private.play_session(
  user_id uuid primary key references auth.users(id) on delete cascade,
  generation bigint not null default 0 check(generation between 0 and 9007199254740991),
  key_hash text check(key_hash is null or key_hash ~ '^[0-9a-f]{64}$'),
  expires_at timestamptz not null default '-infinity'
);
alter table dravio_private.play_session enable row level security;
revoke all on dravio_private.play_session from public,anon,authenticated,service_role;
grant select,insert,update on dravio_private.play_session to dravio_game_worker;
create policy play_worker_read on dravio_private.play_session for select to dravio_game_worker using(true);
create policy play_worker_insert on dravio_private.play_session for insert to dravio_game_worker with check(true);
create policy play_worker_update on dravio_private.play_session for update to dravio_game_worker using(true) with check(true);
-- Generation retained on release to fence stale transfer confirmations.
commit;
