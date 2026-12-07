-- Isolated CI only. Real PostgreSQL, simulated auth identity. No live data.
begin;
do $$
declare p record;
begin
  select * into p from dravio_private.idle_project(1000,100000000,0,0,0,72000000);
  if p.available_micro<>32400000 or p.next_settled_ms<>72000000 then raise exception '12h cap %',p; end if;
  select * into p from dravio_private.idle_project(1000,100,95,3999,0,1000);
  if p.available_micro<>100 or p.next_remainder<>0 then raise exception 'capacity %',p; end if;
  select * into p from dravio_private.idle_project(1000,100000,7,3,1000,0);
  if p.available_micro<>7 or p.next_remainder<>3 or p.next_settled_ms<>1000 then raise exception 'clock backwards %',p; end if;
  select * into p from dravio_private.idle_project(1,10000,0,0,0,1000);
  if p.available_micro<>0 or p.next_remainder<>3000 then raise exception 'fractional %',p; end if;
  select * into p from dravio_private.idle_project(1,10000,0,3000,1000,2000);
  if p.available_micro<>1 or p.next_remainder<>2000 then raise exception 'fraction carry %',p; end if;
end $$;
insert into auth.users(id) values ('00000000-0000-4000-8000-000000000021'),('00000000-0000-4000-8000-000000000022');
insert into dravio_private.idle_wallet(user_id,gold_micro) values ('00000000-0000-4000-8000-000000000021',7);
insert into dravio_private.idle_habitat(user_id,habitat_id,rate_micro_per_sec,cap_micro,settled_ms)
values ('00000000-0000-4000-8000-000000000021','meadow',1000,10000,1),
       ('00000000-0000-4000-8000-000000000021','pond',1000,20000,1);
set local role authenticated;
select set_config('request.jwt.claim.sub','00000000-0000-4000-8000-000000000021',true);
do $$
declare r jsonb; first jsonb;
begin
  r:=public.dravio_idle_read();
  if r->>'status'<>'ready' or (r->>'gold_micro')::bigint<>7 or (r->>'revision')::bigint<>0 or jsonb_array_length(r->'habitats')<>2 then raise exception 'read %',r; end if;
  first:=public.dravio_idle_collect(0,'00000000-0000-4000-8000-000000000031');
  if first->>'status'<>'collected' or (first->>'collected_micro')::bigint<>30000 or (first->>'gold_micro')::bigint<>30007 then raise exception 'collect %',first; end if;
  r:=public.dravio_idle_collect(0,'00000000-0000-4000-8000-000000000031');
  if r<>first then raise exception 'retry %',r; end if;
  r:=public.dravio_idle_collect(0,'00000000-0000-4000-8000-000000000032');
  if r->>'status'<>'conflict' then raise exception 'stale %',r; end if;
  r:=public.dravio_idle_collect(1,'00000000-0000-4000-8000-000000000031');
  if r->>'status'<>'conflict' then raise exception 'reused request %',r; end if;
  begin
    update dravio_private.idle_wallet set gold_micro=9999999;
    raise exception 'direct wallet write allowed';
  exception when insufficient_privilege then null;
  end;
  begin
    update dravio_private.idle_habitat set rate_micro_per_sec=99999999;
    raise exception 'direct rate write allowed';
  exception when insufficient_privilege then null;
  end;
end $$;
select set_config('request.jwt.claim.sub','00000000-0000-4000-8000-000000000022',true);
do $$
begin
  if public.dravio_idle_read()->>'status'<>'not_enrolled' or public.dravio_idle_collect(1,'00000000-0000-4000-8000-000000000032')->>'status'<>'not_enrolled' then raise exception 'cross-user'; end if;
end $$;
reset role;
do $$
begin
  if (select gold_micro from dravio_private.idle_wallet)<>30007 or (select revision from dravio_private.idle_wallet)<>1 then raise exception 'wallet changed unexpectedly'; end if;
  if exists(select 1 from dravio_private.idle_habitat where stored_micro<>0 or settled_ms=1) then raise exception 'cursor not settled'; end if;
end $$;
set local role anon;
do $$
begin
  begin
    perform public.dravio_idle_read();
    raise exception 'anon read allowed';
  exception when insufficient_privilege then null;end;
  begin
    perform public.dravio_idle_collect(0,'00000000-0000-4000-8000-000000000032');
    raise exception 'anon collect allowed';
  exception when insufficient_privilege then null;end;
end $$;
rollback;
