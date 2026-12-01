-- Isolated PostgreSQL contract only. Fake records test atomic aggregate storage, not Domain correctness.
begin;
insert into auth.users(id) values ('00000000-0000-4000-8000-000000000041');
set local role service_role;
do $$
declare uid uuid:='00000000-0000-4000-8000-000000000041';
    first jsonb:='{"Revision":0,"Snapshot":"initial","Ledger":{"StoredMicro":0},"LastReply":null}';
    next jsonb:='{"Revision":1,"Snapshot":"credited","Ledger":{"StoredMicro":0},"LastReply":{"CollectedMicro":100}}';
    stale jsonb:='{"Revision":1,"Snapshot":"stale","Ledger":{"StoredMicro":100},"LastReply":null}';
begin
    if dravio_private.server_record_read(uid) is not null then raise exception 'unexpected record';end if;
    if not dravio_private.server_record_create(uid,first) then raise exception 'initial create';end if;
    if dravio_private.server_record_create(uid,first) then raise exception 'duplicate create';end if;
    if not dravio_private.server_record_cas(uid,0,next) then raise exception 'first CAS';end if;
    if dravio_private.server_record_cas(uid,0,stale) then raise exception 'stale CAS';end if;
    if dravio_private.server_record_read(uid)::jsonb<>next then raise exception 'partial aggregate';end if;
    begin
        perform dravio_private.server_record_cas(uid,1,'{"Revision":3,"Snapshot":"bad","Ledger":{}}');
        raise exception 'invalid revision accepted';
    exception when invalid_parameter_value then null;end;
end $$;
reset role;
set local role authenticated;
do $$
begin
    begin
        perform dravio_private.server_record_read('00000000-0000-4000-8000-000000000041');
        raise exception 'client read allowed';
    exception when insufficient_privilege then null;end;
    begin
        perform dravio_private.server_record_cas('00000000-0000-4000-8000-000000000041',1,'{}');
        raise exception 'client CAS allowed';
    exception when insufficient_privilege then null;end;
    begin
        perform 1 from dravio_private.server_account_state;
        raise exception 'client table read allowed';
    exception when insufficient_privilege then null;end;
end $$;
reset role;
set local role anon;
do $$
begin
    begin
        perform dravio_private.server_record_read('00000000-0000-4000-8000-000000000041');
        raise exception 'anonymous read allowed';
    exception when insufficient_privilege then null;end;
end $$;
rollback;
