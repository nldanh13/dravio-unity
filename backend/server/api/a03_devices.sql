-- Apply after A01. Device IDs are user-install labels, NOT authentication factors.
begin;
alter table dravio_private.play_session add column device_id uuid;
create table dravio_private.play_device(
 user_id uuid not null references auth.users(id) on delete cascade,
 device_id uuid not null,
 platform text not null check(platform in ('editor','android','ios','windows','mac','linux','other')),
 first_seen timestamptz not null default clock_timestamp(),
 last_seen timestamptz not null default clock_timestamp(),
 primary key(user_id,device_id)
);
create table dravio_private.play_security_event(
 user_id uuid not null references auth.users(id) on delete cascade,
 event_id uuid not null,
 kind text not null check(kind in ('acquired','transferred','released','removed')),
 device_id uuid not null,
 at timestamptz not null default clock_timestamp(),
 primary key(user_id,event_id)
);
create index play_security_event_recent on dravio_private.play_security_event(user_id,at desc,event_id desc);
alter table dravio_private.play_device enable row level security;
alter table dravio_private.play_security_event enable row level security;
revoke all on dravio_private.play_device,dravio_private.play_security_event from public,anon,authenticated,service_role;
grant select,insert,update,delete on dravio_private.play_device to dravio_game_worker;
grant select,insert,delete on dravio_private.play_security_event to dravio_game_worker;
create policy worker_device on dravio_private.play_device for all to dravio_game_worker using(true) with check(true);
create policy worker_security_read on dravio_private.play_security_event for select to dravio_game_worker using(true);
create policy worker_security_insert on dravio_private.play_security_event for insert to dravio_game_worker with check(true);
create policy worker_security_prune on dravio_private.play_security_event for delete to dravio_game_worker using(true);
commit;
