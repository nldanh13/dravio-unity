"""Isolated CI PostgreSQL only. No hosted DB, no production credentials."""
import concurrent.futures
import json
import subprocess
import threading
import uuid

BASE = ["psql", "-h", "localhost", "-U", "postgres", "-d", "dravio_ci",
        "-v", "ON_ERROR_STOP=1", "-qAt"]
PAYLOAD = json.dumps({"format": "dravio-save", "schemaVersion": 10,
                      "state": {}, "checksum": "a" * 64})

def sql(query):
    result = subprocess.run(BASE, input=query, text=True, capture_output=True,
                            check=True, timeout=20)
    return result.stdout.splitlines()

def write(owner, expected, barrier, payload=PAYLOAD, operation=None):
    operation = operation or uuid.uuid4()
    barrier.wait(timeout=10)
    lines = sql(f"""
        begin;
        set local role authenticated;
        select set_config('request.jwt.claim.sub','{owner}',true);
        select public.dravio_write_backup({expected},'{operation}', $payload${payload}$payload$);
        commit;
    """)
    return json.loads(next(line for line in lines if line.startswith("{")))

def race(owner, expected):
    barrier = threading.Barrier(2)
    with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
        futures = [pool.submit(write, owner, expected, barrier, PAYLOAD, uuid.uuid4())
                   for _ in range(2)]
        results = [f.result() for f in futures]
    assert sorted(r["status"] for r in results) == ["conflict", "saved"], results
    assert all(r["revision"] == expected + 1 for r in results), results

owner = uuid.uuid4()
others = [uuid.uuid4() for _ in range(8)]
try:
    sql("insert into auth.users(id) values " +
        ",".join(f"('{u}')" for u in [owner] + others) + ";")
    race(owner, 0)
    race(owner, 1)
    barrier = threading.Barrier(len(others))
    with concurrent.futures.ThreadPoolExecutor(max_workers=len(others)) as pool:
        futures = [pool.submit(write, u, 0, barrier) for u in others]
        assert all(f.result() == {"status": "saved", "revision": 1} for f in futures)
    assert sql(f"select revision from public.dravio_cloud_backups where user_id='{owner}';") == ["2"]
    print("O01_CONCURRENCY: two create/update races and eight isolated concurrent accounts passed")
finally:
    sql("delete from auth.users where id in (" +
        ",".join(f"'{u}'" for u in [owner] + others) + ");")
