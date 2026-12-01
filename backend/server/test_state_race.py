"""PostgreSQL isolated CI: aggregate CAS, simultaneous competing successors."""
import concurrent.futures
import json
import subprocess
import threading
import uuid

BASE=["psql","-h","localhost","-U","postgres","-d","dravio_ci","-qAt","-v","ON_ERROR_STOP=1"]
def sql(query):
    return subprocess.run(BASE,input=query,text=True,capture_output=True,check=True,timeout=20).stdout.splitlines()
uid=uuid.uuid4()
initial=json.dumps({"Revision":0,"Snapshot":"initial","Ledger":{"StoredMicro":100},"LastReply":None})
barrier=threading.Barrier(2)
def update(label):
    record=json.dumps({"Revision":1,"Snapshot":label,"Ledger":{"StoredMicro":0},"LastReply":{"CollectedMicro":100,"Marker":label}})
    barrier.wait(timeout=10)
    result=sql(f"set role service_role; select dravio_private.server_record_cas('{uid}',0,$record${record}$record$);")
    return label,result==["t"],json.loads(record)
try:
    sql(f"insert into auth.users(id) values ('{uid}');")
    assert sql(f"set role service_role; select dravio_private.server_record_create('{uid}',$record${initial}$record$);")==["t"]
    with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
        a,b=[pool.submit(update,x) for x in ("A","B")]
        results=[a.result(),b.result()]
    assert sum(r[1] for r in results)==1,results
    winner=next(r for r in results if r[1])
    actual=json.loads(sql(f"set role service_role; select dravio_private.server_record_read('{uid}');")[0])
    assert actual==winner[2],actual
    print("O02_SERVER_CAS: one winner, complete state/ledger/receipt persisted")
finally:
    sql(f"delete from auth.users where id='{uid}';")
