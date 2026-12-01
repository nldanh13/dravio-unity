"""Isolated PostgreSQL CI. Two simultaneous claims; no real users."""
import concurrent.futures
import json
import subprocess
import threading
import uuid

BASE = ["psql", "-h", "localhost", "-U", "postgres", "-d", "dravio_ci",
        "-v", "ON_ERROR_STOP=1", "-qAt"]
def sql(query):
    return subprocess.run(BASE, input=query, text=True, capture_output=True,
                          check=True, timeout=20).stdout.splitlines()

owner = uuid.uuid4()
other = uuid.uuid4()
def claim(uid, req, barrier):
    barrier.wait(timeout=10)
    rows = sql(f"""
      begin;
      set local role authenticated;
      select set_config('request.jwt.claim.sub','{uid}',true);
      select public.dravio_idle_collect(0,'{req}');
      commit;
    """)
    return json.loads(next(x for x in rows if x.startswith("{")))

try:
    sql(f"insert into auth.users(id) values ('{owner}'),('{other}');")
    sql(f"insert into dravio_private.idle_wallet(user_id) values ('{owner}'),('{other}');")
    sql(f"""insert into dravio_private.idle_habitat
      (user_id,habitat_id,rate_micro_per_sec,cap_micro,settled_ms)
      values ('{owner}','meadow',1000,10000,1),('{other}','meadow',1000,20000,1);""")
    barrier = threading.Barrier(3)
    with concurrent.futures.ThreadPoolExecutor(max_workers=3) as pool:
        a, b, c = [pool.submit(claim, uid, uuid.uuid4(), barrier)
                   for uid in (owner, owner, other)]
        results = [a.result(), b.result()]
        independent = c.result()
    assert sorted(r["status"] for r in results) == ["collected", "conflict"], results
    assert independent["status"] == "collected" and independent["collected_micro"] == 20000
    assert sql(f"select gold_micro,revision from dravio_private.idle_wallet where user_id='{owner}';") == ["10000|1"]
    print("O02_IDLE_CONCURRENCY: same-account race paid once; second account independent")
finally:
    sql(f"delete from auth.users where id in ('{owner}','{other}');")
