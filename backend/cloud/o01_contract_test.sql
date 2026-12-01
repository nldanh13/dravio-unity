-- Test only on isolated PostgreSQL with Supabase-compatible test identity roles.
-- Run after o01_schema.sql. All test data rolled back.
begin;
insert into auth.users(id) values ('00000000-0000-4000-8000-000000000001'),('00000000-0000-4000-8000-000000000002');
set local role authenticated;
select set_config('request.jwt.claim.sub','00000000-0000-4000-8000-000000000001',true);
do $$
declare p text := '{"format":"dravio-save","schemaVersion":10,"state":{},"checksum":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"}';
r jsonb;
begin
  r:=public.dravio_write_backup(0,'00000000-0000-4000-8000-000000000011',p);
  if r <> '{"status":"saved","revision":1}'::jsonb then raise exception 'initial save %',r; end if;
  r:=public.dravio_write_backup(0,'00000000-0000-4000-8000-000000000011',p);
  if r <> '{"status":"saved","revision":1}'::jsonb then raise exception 'retry %',r; end if;
  r:=public.dravio_write_backup(0,'00000000-0000-4000-8000-000000000012',p);
  if r <> '{"status":"conflict","revision":1}'::jsonb then raise exception 'stale %',r; end if;
  r:=public.dravio_write_backup(1,'00000000-0000-4000-8000-000000000012',p);
  if r <> '{"status":"saved","revision":2}'::jsonb then raise exception 'second save %',r; end if;
  r:=public.dravio_write_backup(1,'00000000-0000-4000-8000-000000000012',p||' ');
  if r <> '{"status":"conflict","revision":2}'::jsonb then raise exception 'changed retry %',r; end if;
  r:=public.dravio_write_backup(2,'00000000-0000-4000-8000-000000000013','{}');
  if r->>'status'<>'invalid' then raise exception 'invalid envelope'; end if;
  if (select revision from public.dravio_cloud_backups)<>2 then raise exception 'unexpected mutation'; end if;
  begin
    update public.dravio_cloud_backups set revision=3;
    raise exception 'direct write unexpectedly permitted';
  exception when insufficient_privilege then null;
  end;
end $$;
select set_config('request.jwt.claim.sub','00000000-0000-4000-8000-000000000002',true);
do $$
begin
  if exists(select user_id from public.dravio_cloud_backups) then raise exception 'cross-user read'; end if;
  if public.dravio_write_backup(2,'00000000-0000-4000-8000-000000000013','{"format":"dravio-save","schemaVersion":10,"state":{},"checksum":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"}') <> '{"status":"conflict","revision":0}'::jsonb then raise exception 'cross-user overwrite'; end if;
end $$;
reset role;
set local role anon;
do $$
begin
  begin
    perform user_id from public.dravio_cloud_backups;
    raise exception 'anonymous read allowed';
  exception when insufficient_privilege then null;
  end;
  begin
    perform public.dravio_write_backup(0,'00000000-0000-4000-8000-000000000013','{}');
    raise exception 'anonymous write allowed';
  exception when insufficient_privilege then null;
  end;
end $$;
rollback;
