#!/usr/bin/env python3
"""Makes the cast models with the Meshy API, using the key in MESHY_API_KEY (never printed).

  meshy_pull.py probe <outdir>          credit balance, the API's own tasks and the animation library.
  meshy_pull.py make <imgdir> <outdir>  for every entry of momnext/Meshy/cast.json that has its pictures in <imgdir>/<id>/
                                        (front first, then side and back): Multi-Image to 3D in an A pose, auto-rig, one
                                        animation task per clip, then the rigged FBX and each clip FBX into <outdir>/<id>/.
                                        Characters run side by side. Task ids go to momnext/Meshy/done.json, so a rerun
                                        reuses a model that is already made and only redoes what failed.

cast.json entry: "mom": {"height": 1.75, "type": "biped", "clips": {"Idle": 0, "Run": 16, ...}}
                 "classic_b": {"same_as": "boy"}   copies another entry's result under a second id.
The pictures never enter the repository: the workflow gets them through an encrypted one-time inbox (see the workflow).
"""
import base64, json, os, shutil, sys, threading, time, urllib.request, urllib.error
from concurrent.futures import ThreadPoolExecutor

API = "https://api.meshy.ai/openapi/v1"
KEY = os.environ.get("MESHY_API_KEY", "").strip()
DONE = "momnext/Meshy/done.json"
_lock = threading.Lock()


def log(*a):
    with _lock: print(*a, flush=True)


def call(method, path, body=None, tries=5):
    url = path if path.startswith("http") else API + path
    data = json.dumps(body).encode() if body is not None else None
    for i in range(tries):
        req = urllib.request.Request(url, data=data, method=method,
                                     headers={"Authorization": "Bearer " + KEY, "Content-Type": "application/json"})
        try:
            with urllib.request.urlopen(req, timeout=120) as r:
                return json.loads(r.read() or b"null")
        except urllib.error.HTTPError as e:
            msg = e.read()[:400].decode("utf-8", "replace")
            if e.code in (429, 500, 502, 503, 504) and i < tries - 1:
                time.sleep(8 * (i + 1)); continue
            raise RuntimeError(f"MESHY {method} {path.split('?')[0]} -> HTTP {e.code}: {msg}")
        except (urllib.error.URLError, TimeoutError) as e:
            if i < tries - 1: time.sleep(8 * (i + 1)); continue
            raise RuntimeError(f"MESHY {method} {path.split('?')[0]} -> {e}")


def wait(kind, tid, label, limit=2400):
    t0 = time.time()
    while True:
        t = call("GET", kind + "/" + tid if kind.startswith("http") else f"/{kind}/{tid}")
        st = t.get("status")
        if st == "SUCCEEDED":
            log(f"  {label}: done in {int(time.time() - t0)} s"); return t
        if st in ("FAILED", "CANCELED", "EXPIRED"): raise RuntimeError(f"{label}: {st} {t.get('task_error')}")
        if time.time() - t0 > limit: raise RuntimeError(f"{label}: still {st} after {limit} s")
        time.sleep(15)


def fetch(url, path):
    for i in range(5):
        try:
            with urllib.request.urlopen(url, timeout=300) as r, open(path, "wb") as f:
                f.write(r.read())
            return os.path.getsize(path)
        except Exception:  # noqa
            if i == 4: raise
            time.sleep(6 * (i + 1))


def task_id(r): return r.get("result") or r.get("id")


def outputs(t):
    """The finished task's files: Meshy puts them in "result" on some endpoints and at the top level on others."""
    for k in ("result", "output"):
        if isinstance(t.get(k), dict): return t[k]
    return t


def probe(out):
    os.makedirs(out, exist_ok=True)
    try: log("MESHY balance:", call("GET", "/balance"))
    except RuntimeError as e: log(e)
    for kind in ("multi-image-to-3d", "image-to-3d", "rigging"):
        try:
            r = call("GET", f"/{kind}?page_size=50&sort_by=-created_at")
            rows = r if isinstance(r, list) else r.get("data", [])
            log(f"MESHY {kind} tasks made with the API: {len(rows)}")
            for t in rows[:50]: log("  ", t.get("id"), t.get("status"), t.get("created_at"))
        except RuntimeError as e: log(e)
    try:
        lib = call("GET", "/animations/library")
        json.dump(lib, open(os.path.join(out, "animation_library.json"), "w"), indent=1)
        log("MESHY animation library entries:", len(lib) if isinstance(lib, list) else len(lib.get("data", lib)))
    except RuntimeError as e: log(e)


def data_uri(path):
    mime = "image/png" if path.lower().endswith(".png") else "image/jpeg"
    return f"data:{mime};base64," + base64.b64encode(open(path, "rb").read()).decode()


def save_done(cid, rec):
    with _lock:
        done = json.load(open(DONE)) if os.path.exists(DONE) else {}
        done[cid] = rec
        json.dump(done, open(DONE, "w"), indent=1, sort_keys=True)


TEXT3D = API.replace("/v1", "/v2") + "/text-to-3d"


def make_prop(cid, c, d, rec):
    """An obstacle prop from words (Text to 3D, Smart Topology for a light game mesh), saved as model.glb."""
    if not rec.get("model"):
        body = {"prompt": c["prompt"], "ai_model": "meshy-t2.5", "target_polycount": int(c.get("polycount", 6000)),
                "topology": "triangle", "should_texture": True, "texture_model": "meshy-n1", "origin_at": "bottom",
                "target_formats": ["glb"]}
        rec["model"] = task_id(call("POST", TEXT3D, body)); save_done(cid, rec)
        log(f"{cid}: prop task started")
    mt = wait(TEXT3D, rec["model"], f"{cid} prop")
    if mt.get("thumbnail_url"):
        try: fetch(mt["thumbnail_url"], os.path.join(d, "thumb.png"))
        except Exception: pass  # noqa
    mo = mt.get("model_urls") or {}
    if not mo.get("glb"): raise RuntimeError(f"{cid}: the prop has no GLB ({sorted(mo)})")
    log(f"  {cid} prop glb", fetch(mo["glb"], os.path.join(d, "model.glb")), "bytes")
    rec["ok"] = True; save_done(cid, rec); log(f"MESHY {cid}: ready"); return True


def make_one(cid, c, imgdir, out, done):
    rec = dict(done.get(cid) or {}); rec.pop("ok", None); rec.pop("error", None)
    d = os.path.join(out, cid); os.makedirs(d, exist_ok=True)
    if c.get("type") == "prop":
        try: return make_prop(cid, c, d, rec)
        except Exception as e:  # noqa
            rec["error"] = str(e)[:300]; save_done(cid, rec); log(f"MESHY {cid} FAILED: {e}"); return False
    quad = c.get("type") == "quadruped"
    try:
        if not rec.get("model"):
            pics = sorted(os.path.join(imgdir, cid, f) for f in os.listdir(os.path.join(imgdir, cid)))[:4]
            body = {"image_urls": [data_uri(p) for p in pics], "ai_model": "latest", "should_texture": True,
                    "texture_resolution": "2k", "enable_pbr": False, "should_remesh": True, "topology": "triangle",
                    "target_polycount": int(c.get("polycount", 30000)), "image_enhancement": True}
            if c.get("type") == "static": body["origin_at"] = "bottom"
            if c.get("type", "biped") == "biped": body["pose_mode"] = "a-pose"
            rec["model"] = task_id(call("POST", "/multi-image-to-3d", body)); save_done(cid, rec)
            log(f"{cid}: model task started from {len(pics)} pictures")
        mt = wait("multi-image-to-3d", rec["model"], f"{cid} model")
        thumb = mt.get("thumbnail_url") or outputs(mt).get("thumbnail_url")
        if thumb:
            try: fetch(thumb, os.path.join(d, "thumb.png"))
            except Exception: pass  # noqa
        if c.get("type") == "static":   # a ride or prop: no rig, the GLB goes on the Blender ride's skeleton (fit_ride.py)
            mo = mt.get("model_urls") or outputs(mt).get("model_urls") or {}
            if not mo.get("glb"): raise RuntimeError(f"{cid}: the model has no GLB ({sorted(mo)})")
            log(f"  {cid} model glb", fetch(mo["glb"], os.path.join(d, "model.glb")), "bytes")
            rec["ok"] = True; save_done(cid, rec); log(f"MESHY {cid}: ready"); return True
        if not rec.get("rig"):
            rb = {"input_task_id": rec["model"], "animation_type": "quadruped" if quad else "biped"}
            if c.get("height"): rb["height_meters"] = float(c["height"])
            if not quad: rb["skeleton_template"] = "mixamo"
            rec["rig"] = task_id(call("POST", "/rigging", rb)); save_done(cid, rec)
        ro = outputs(wait("rigging", rec["rig"], f"{cid} rig"))
        url = ro.get("rigged_character_fbx_url")
        if not url: raise RuntimeError(f"{cid}: the rig has no FBX ({sorted(ro.keys())})")
        log(f"  {cid} rigged fbx", fetch(url, os.path.join(d, "rig.fbx")), "bytes")
        clips = {k: v for k, v in (c.get("clips") or {}).items() if v is not None}
        anims = rec.setdefault("anims", {})
        for name, aid in clips.items():
            if not anims.get(name):
                anims[name] = task_id(call("POST", "/animations", {"rig_task_id": rec["rig"], "action_id": int(aid)}))
                save_done(cid, rec)
        for name in clips:
            u = outputs(wait("animations", anims[name], f"{cid} clip {name}")).get("animation_fbx_url")
            if u: fetch(u, os.path.join(d, f"clip_{name}.fbx"))
            else: log(f"  {cid} clip {name}: no FBX in the result")
        rec["ok"] = True; save_done(cid, rec)
        log(f"MESHY {cid}: ready")
        return True
    except Exception as e:  # noqa  one character failing must not stop the others
        log(f"MESHY {cid} FAILED: {e}")
        rec["error"] = str(e)[:300]; save_done(cid, rec)
        return False


def make(imgdir, out):
    cast = json.load(open("momnext/Meshy/cast.json"))
    os.makedirs(out, exist_ok=True)
    done = json.load(open(DONE)) if os.path.exists(DONE) else {}
    only = [s for s in os.environ.get("MESHY_ONLY", "").split(",") if s]
    jobs = {}
    for cid, c in cast.items():
        if cid.startswith("_") or c.get("same_as") or (only and cid not in only): continue
        if c.get("type") != "prop" and not (os.path.isdir(os.path.join(imgdir, cid)) or (done.get(cid) or {}).get("model")):
            log(f"{cid}: no pictures and no model yet, skipped"); continue
        jobs[cid] = c
    log(f"MESHY making {len(jobs)} characters: {', '.join(jobs)}")
    with ThreadPoolExecutor(max_workers=8) as ex:
        res = dict(zip(jobs, ex.map(lambda k: make_one(k, jobs[k], imgdir, out, done), jobs)))
    for cid, c in cast.items():
        src = c.get("same_as") if isinstance(c, dict) else None
        if src and res.get(src):
            shutil.rmtree(os.path.join(out, cid), ignore_errors=True)
            shutil.copytree(os.path.join(out, src), os.path.join(out, cid))
            log(f"{cid}: same model as {src}")
    try: log("MESHY balance after:", call("GET", "/balance"))
    except RuntimeError as e: log(e)
    bad = [k for k, v in res.items() if not v]
    log(f"MESHY done: {len(res) - len(bad)} ready, {len(bad)} failed {bad}")


if __name__ == "__main__":
    if not KEY: raise SystemExit("MESHY_API_KEY is not set as a repository secret yet")
    if sys.argv[1] == "probe": probe(sys.argv[2])
    elif sys.argv[1] == "make": make(sys.argv[2], sys.argv[3])
    else: raise SystemExit("usage: meshy_pull.py probe <out> | make <imgdir> <out>")
