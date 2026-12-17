#!/usr/bin/env python3
"""Pulls the cast models from Meshy into the repo, using the Meshy API key in MESHY_API_KEY (never printed).

  meshy_pull.py probe <outdir>   lists the account's tasks (ids, type, status, time, whether a model is there),
                                 the credit balance and the animation library, so we can map tasks to cast ids.
  meshy_pull.py build <outdir>   for every entry in momnext/Meshy/cast.json: remesh -> rig -> one animation task per
                                 clip, then downloads the rigged FBX and each clip FBX into <outdir>/<id>/.

cast.json entry: "mom": {"task": "<image-to-3d task id>", "polycount": 30000, "height": 1.65,
                         "type": "biped", "clips": {"Idle": 0, "Run": 0, ...}}
"task" may instead be "url:<public glb url>" is not supported on purpose: only tasks from this account are used.
"""
import json, os, sys, time, urllib.request, urllib.error

API = "https://api.meshy.ai/openapi/v2"
KEY = os.environ.get("MESHY_API_KEY", "").strip()


def call(method, path, body=None, tries=4):
    url = path if path.startswith("http") else API + path
    data = json.dumps(body).encode() if body is not None else None
    for i in range(tries):
        req = urllib.request.Request(url, data=data, method=method,
                                     headers={"Authorization": "Bearer " + KEY, "Content-Type": "application/json"})
        try:
            with urllib.request.urlopen(req, timeout=60) as r:
                return json.loads(r.read() or b"null")
        except urllib.error.HTTPError as e:
            msg = e.read()[:400].decode("utf-8", "replace")
            if e.code in (429, 500, 502, 503, 504) and i < tries - 1:
                time.sleep(5 * (i + 1)); continue
            raise SystemExit(f"MESHY {method} {path} -> HTTP {e.code}: {msg}")
        except urllib.error.URLError as e:
            if i < tries - 1: time.sleep(5 * (i + 1)); continue
            raise SystemExit(f"MESHY {method} {path} -> {e}")


def wait(task_id, label, limit=1800):
    t0 = time.time()
    while True:
        t = call("GET", f"/tasks/{task_id}")
        st = t.get("status")
        if st == "SUCCEEDED": print(f"  {label}: done ({t.get('consumed_credits')} credits)"); return t
        if st in ("FAILED", "CANCELED"): raise SystemExit(f"  {label}: {st} {t.get('task_error')}")
        if time.time() - t0 > limit: raise SystemExit(f"  {label}: still {st} after {limit}s")
        time.sleep(10)


def fetch(url, path):
    for i in range(4):
        try:
            with urllib.request.urlopen(url, timeout=300) as r, open(path, "wb") as f:
                f.write(r.read())
            return os.path.getsize(path)
        except Exception as e:  # noqa
            if i == 3: raise
            time.sleep(5 * (i + 1))


def probe(out):
    os.makedirs(out, exist_ok=True)
    rows = []
    for page in range(1, 6):
        r = call("GET", f"/tasks?page_num={page}&page_size=100")
        for t in r.get("data") or []:
            o = t.get("output") or {}
            rows.append({"id": t.get("id"), "type": t.get("type"), "status": t.get("status"),
                         "created": time.strftime("%Y-%m-%d %H:%M", time.gmtime((t.get("created_at") or 0) / 1000)),
                         "credits": t.get("consumed_credits"),
                         "formats": sorted((o.get("model_urls") or {}).keys()),
                         "has_thumb": bool(o.get("thumbnail_url"))})
            if o.get("thumbnail_url") and t.get("type") in ("image-to-3d", "multi-image-to-3d"):
                try: fetch(o["thumbnail_url"], os.path.join(out, f"thumb_{t['id']}.png"))
                except Exception as e: print("thumb failed", t.get("id"), e)
        if not r.get("has_more"): break
    print(f"MESHY tasks visible to the API: {len(rows)}")
    for x in rows: print("  ", x)
    json.dump(rows, open(os.path.join(out, "tasks.json"), "w"), indent=1)
    try:
        b = call("GET", "/balance"); print("MESHY balance:", b)
    except SystemExit as e: print(e)
    try:
        lib = call("GET", "/animations/library")
        json.dump(lib, open(os.path.join(out, "animation_library.json"), "w"), indent=1)
        n = len(lib) if isinstance(lib, list) else len(lib.get("data", lib))
        print("MESHY animation library entries:", n)
    except SystemExit as e: print(e)


def build(out):
    cast = json.load(open("momnext/Meshy/cast.json"))
    os.makedirs(out, exist_ok=True)
    done = json.load(open("momnext/Meshy/done.json")) if os.path.exists("momnext/Meshy/done.json") else {}
    only = [s for s in os.environ.get("MESHY_ONLY", "").split(",") if s]
    for cid, c in cast.items():
        if cid.startswith("_") or (only and cid not in only): continue
        if not c.get("task"): print(cid, ": no task yet"); continue
        if done.get(cid) == c and not only: print(cid, ": already pulled"); continue
        print(f"MESHY {cid}")
        d = os.path.join(out, cid); os.makedirs(d, exist_ok=True)
        rem = call("POST", "/remesh", {"input_task_id": c["task"], "topology": "triangle",
                                       "target_polycount": int(c.get("polycount", 30000)), "target_formats": ["glb", "fbx"]})
        rid = rem.get("id") or rem.get("result")
        wait(rid, "remesh")
        rig_body = {"input_task_id": rid, "animation_type": c.get("type", "biped")}
        if c.get("height"): rig_body["height_meters"] = float(c["height"])
        if c.get("type", "biped") == "biped": rig_body["skeleton_template"] = c.get("skeleton", "mixamo")
        rig = call("POST", "/rigging", rig_body)
        gid = rig.get("id") or rig.get("result")
        rt = wait(gid, "rig")
        ro = rt.get("output") or {}
        print("  rigged fbx", fetch(ro["rigged_character_fbx_url"], os.path.join(d, "rig.fbx")), "bytes")
        ba = ro.get("basic_animations") or {}
        for k, name in (("walking_fbx_url", "Walk"), ("running_fbx_url", "Run_basic")):
            if ba.get(k): fetch(ba[k], os.path.join(d, f"clip_{name}.fbx"))
        for name, aid in (c.get("clips") or {}).items():
            if not aid: continue
            a = call("POST", "/animations", {"rig_task_id": gid, "action_id": int(aid)})
            at = wait(a.get("id") or a.get("result"), f"clip {name}")
            u = (at.get("output") or {}).get("animation_fbx_url")
            if u: print(f"  clip {name}", fetch(u, os.path.join(d, f"clip_{name}.fbx")), "bytes")
        done[cid] = c
        json.dump(done, open("momnext/Meshy/done.json", "w"), indent=1, sort_keys=True)


if __name__ == "__main__":
    if not KEY: raise SystemExit("MESHY_API_KEY is not set as a repository secret yet")
    {"probe": probe, "build": build}[sys.argv[1]](sys.argv[2])
