"""App Store Connect steps for the Unity iPhone update of Run from Mom (used by .github/workflows/momnext-ios.yml).
Prints no secret values. Never submits anything for review; leaves price, tax, agreements, age rating and privacy alone,
and never touches a version that is live or in review.

  asc_ios.py state   <meta.json>                     what the app, its versions, its app info and its last builds look like
  asc_ios.py prepare <meta.json>                     version (meta "version") exists and is editable; subtitle, keywords, what's new
  asc_ios.py attach  <meta.json> <build> [minutes]   waits until that build is processed (VALID), then puts it on the version
"""
import json, os, re, sys, textwrap, time
import jwt, requests

A = "https://api.appstoreconnect.apple.com"
EDITABLE = ("PREPARE_FOR_SUBMISSION", "DEVELOPER_REJECTED", "REJECTED", "METADATA_REJECTED", "INVALID_BINARY")
LIVEISH = ("READY_FOR_SALE", "READY_FOR_DISTRIBUTION", "REPLACED_WITH_NEW_INFO", "REPLACED_WITH_NEW_VERSION")


def token():
    body = re.sub(r'-----[A-Z ]*-----|\s', '', os.environ['ASC_KEY_P8'])
    pem = "-----BEGIN PRIVATE KEY-----\n" + "\n".join(textwrap.wrap(body, 64)) + "\n-----END PRIVATE KEY-----\n"
    now = int(time.time())
    return jwt.encode({"iss": os.environ['ASC_ISSUER_ID'], "iat": now, "exp": now + 900, "aud": "appstoreconnect-v1"},
                      pem, algorithm="ES256", headers={"kid": os.environ['ASC_KEY_ID'], "typ": "JWT"})


def req(method, path, **kw):
    url = path if path.startswith("http") else A + path
    for i in range(4):
        try:
            return requests.request(method, url, headers={"Authorization": "Bearer " + token(), "Content-Type": "application/json"}, timeout=60, **kw)
        except requests.RequestException as e:
            print("retry", method, path, type(e).__name__, flush=True); time.sleep(5)
    raise SystemExit("network failed: " + path)


def get(path, **params):
    r = req("GET", path, params=params or None)
    if r.status_code >= 300: print("ERR GET", path, r.status_code, r.text[:300].replace("\n", " ")); return {}
    return r.json()


def ok(r, what):
    good = r.status_code < 300
    print(("OK  " if good else "ERR ") + what, r.status_code, "" if good else r.text[:400].replace("\n", " "), flush=True)
    return (r.json() if r.text else {}) if good else None


def app_of(meta):
    d = [a for a in get("/v1/apps", **{"filter[bundleId]": meta["bundle"]}).get("data", []) if a["attributes"]["bundleId"] == meta["bundle"]]
    if not d: raise SystemExit("no App Store Connect app for " + meta["bundle"])
    return d[0]


def versions(app):
    return get(f"/v1/apps/{app}/appStoreVersions", **{"filter[platform]": "IOS", "limit": 20}).get("data", [])


def vstate(v): return v["attributes"].get("appVersionState") or v["attributes"].get("appStoreState")


def istate(i): return i["attributes"].get("state") or i["attributes"].get("appStoreState")


def cmd_state(meta):
    a = app_of(meta); app = a["id"]
    print("app", app, a["attributes"].get("name"), a["attributes"].get("primaryLocale"))
    for v in versions(app):
        b = get(f"/v1/appStoreVersions/{v['id']}/build").get("data")
        print("version", v["attributes"]["versionString"], vstate(v), v["attributes"].get("appStoreState"), "build:", b["attributes"]["version"] if b else "none")
        for l in get(f"/v1/appStoreVersions/{v['id']}/appStoreVersionLocalizations").get("data", []):
            t = l["attributes"]
            print("   ", t["locale"], "keywords", len(t.get("keywords") or ""), "| whatsNew", (t.get("whatsNew") or "")[:60].replace("\n", " "), "| desc", len(t.get("description") or ""))
            sets = get(f"/v1/appStoreVersionLocalizations/{l['id']}/appScreenshotSets").get("data", [])
            print("      screenshots:", ", ".join(x["attributes"]["screenshotDisplayType"] for x in sets) or "none")
    for i in get(f"/v1/apps/{app}/appInfos").get("data", []):
        print("appInfo", i["id"], istate(i))
        for l in get(f"/v1/appInfos/{i['id']}/appInfoLocalizations").get("data", []):
            print("   ", l["attributes"]["locale"], "|", l["attributes"].get("name"), "|", l["attributes"].get("subtitle"))
    for i in get(f"/v1/apps/{app}/inAppPurchasesV2", limit=50).get("data", []):
        print("in-app", i["attributes"].get("productId"), i["attributes"].get("inAppPurchaseType"), i["attributes"].get("state"))
    for b in get("/v1/builds", **{"filter[app]": app, "sort": "-uploadedDate", "limit": 6}).get("data", []):
        t = b["attributes"]; print("build", t.get("version"), t.get("processingState"), t.get("uploadedDate"), "expired" if t.get("expired") else "")
        for bb in get(f"/v1/builds/{b['id']}/buildBundles").get("data", []):
            u = bb["attributes"]
            print("   bundle", u.get("bundleId"), "archs", u.get("supportedArchitectures"), "caps", u.get("requiredCapabilities"), "devices", u.get("deviceProtocols"), "minOS", t.get("minOsVersion"))


def editable_version(meta, app, create):
    vs = versions(app)
    want = meta["version"]
    for v in vs:
        if v["attributes"]["versionString"] == want and vstate(v) not in EDITABLE:
            print("version", want, "is", vstate(v), "- not editable, nothing changed"); return None
    ver = next((v for v in vs if vstate(v) in EDITABLE), None)
    busy = next((v for v in vs if vstate(v) in ("WAITING_FOR_REVIEW", "IN_REVIEW", "PENDING_DEVELOPER_RELEASE", "PROCESSING_FOR_DISTRIBUTION")), None)
    if busy and not ver:
        print("version", busy["attributes"]["versionString"], "is", vstate(busy), "- left alone, no new version made"); return None
    if ver and ver["attributes"]["versionString"] != want:
        r = ok(req("PATCH", f"/v1/appStoreVersions/{ver['id']}", json={"data": {"type": "appStoreVersions", "id": ver["id"],
               "attributes": {"versionString": want}}}), f"rename editable version {ver['attributes']['versionString']} -> {want}")
        if r: ver = r["data"]
    if not ver and create:
        r = ok(req("POST", "/v1/appStoreVersions", json={"data": {"type": "appStoreVersions",
               "attributes": {"platform": "IOS", "versionString": want},
               "relationships": {"app": {"data": {"type": "apps", "id": app}}}}}), "create version " + want)
        ver = r["data"] if r else None
    if ver: print("version", ver["attributes"]["versionString"], vstate(ver), ver["id"])
    return ver


def check_lengths(meta):
    bad = []
    for lc, t in meta["locales"].items():
        if len(t["subtitle"]) > 30: bad.append(f"{lc} subtitle {len(t['subtitle'])} > 30")
        if len(t["keywords"]) > 100: bad.append(f"{lc} keywords {len(t['keywords'])} > 100")
        if len(t["whatsNew"]) > 4000: bad.append(f"{lc} whatsNew too long")
        if "nameIfNew" in t and len(t["nameIfNew"]) > 30: bad.append(f"{lc} name {len(t['nameIfNew'])} > 30")
        print("length", lc, "subtitle", len(t["subtitle"]), "keywords", len(t["keywords"]), "whatsNew", len(t["whatsNew"]))
    if bad: raise SystemExit("too long: " + "; ".join(bad))


def cmd_prepare(meta):
    check_lengths(meta)
    app = app_of(meta)["id"]
    ver = editable_version(meta, app, True)
    if not ver: print("METADATA: not set (no editable version)"); return
    done = []
    # version text: keywords and what's new (the description and the rest stay as copied from the live version)
    locs = {l["attributes"]["locale"]: l for l in get(f"/v1/appStoreVersions/{ver['id']}/appStoreVersionLocalizations").get("data", [])}
    en_desc = (locs.get("en-US") or {}).get("attributes", {}).get("description")
    for lc, t in meta["locales"].items():
        attrs = {"keywords": t["keywords"], "whatsNew": t["whatsNew"]}
        if lc in locs:
            r = ok(req("PATCH", f"/v1/appStoreVersionLocalizations/{locs[lc]['id']}", json={"data": {"type": "appStoreVersionLocalizations",
                   "id": locs[lc]["id"], "attributes": attrs}}), f"keywords + what's new {lc}")
        else:
            if t.get("description") or en_desc: attrs["description"] = t.get("description") or en_desc
            r = ok(req("POST", "/v1/appStoreVersionLocalizations", json={"data": {"type": "appStoreVersionLocalizations",
                   "attributes": dict(attrs, locale=lc), "relationships": {"appStoreVersion": {"data": {"type": "appStoreVersions", "id": ver["id"]}}}}}),
                   f"new version language {lc} with keywords + what's new")
        if r: done.append(lc + " keywords+whatsNew")
    # app info: subtitle (the editable app info that comes with the new version; the name is not changed)
    infos = get(f"/v1/apps/{app}/appInfos").get("data", [])
    info = next((i for i in infos if istate(i) not in LIVEISH), None)
    if not info: print("no editable app info (subtitle not set)")
    else:
        il = {l["attributes"]["locale"]: l for l in get(f"/v1/appInfos/{info['id']}/appInfoLocalizations").get("data", [])}
        for lc, t in meta["locales"].items():
            if lc in il:
                r = ok(req("PATCH", f"/v1/appInfoLocalizations/{il[lc]['id']}", json={"data": {"type": "appInfoLocalizations", "id": il[lc]["id"],
                       "attributes": {"subtitle": t["subtitle"]}}}), "subtitle " + lc)
            else:
                a = {"locale": lc, "subtitle": t["subtitle"]}
                if t.get("nameIfNew"): a["name"] = t["nameIfNew"]
                r = ok(req("POST", "/v1/appInfoLocalizations", json={"data": {"type": "appInfoLocalizations", "attributes": a,
                       "relationships": {"appInfo": {"data": {"type": "appInfos", "id": info["id"]}}}}}), "new app info language " + lc)
            if r: done.append(lc + " subtitle")
    print("METADATA:", ", ".join(done) if done else "nothing set")


def cmd_attach(meta, num, minutes):
    app = app_of(meta)["id"]
    b, st = None, "not there yet"
    end = time.time() + minutes * 60
    while time.time() < end:
        bs = get("/v1/builds", **{"filter[app]": app, "filter[version]": num, "limit": 5}).get("data", [])
        st = bs[0]["attributes"]["processingState"] if bs else "not there yet"
        print(time.strftime("%H:%M:%S"), "build", num, st, flush=True)
        if st == "VALID": b = bs[0]; break
        if st in ("FAILED", "INVALID"): break
        time.sleep(60)
    print("PROCESSING:", st)
    if not b: print("ATTACH: not attached (build", num, st + ")"); return 1
    ver = editable_version(meta, app, True)
    if not ver: print("ATTACH: no editable version"); return 1
    r = ok(req("PATCH", f"/v1/appStoreVersions/{ver['id']}/relationships/build", json={"data": {"type": "builds", "id": b["id"]}}),
           f"build {num} on version {ver['attributes']['versionString']}")
    now = get(f"/v1/appStoreVersions/{ver['id']}/build").get("data")
    v2 = get(f"/v1/appStoreVersions/{ver['id']}").get("data", ver)
    print("ATTACH:", ("build " + now["attributes"]["version"]) if now else "none", "on version", v2["attributes"]["versionString"], vstate(v2))
    return 0 if r and now and now["attributes"]["version"] == str(num) else 1


if __name__ == "__main__":
    meta = json.load(open(sys.argv[2], encoding="utf-8"))
    if sys.argv[1] == "state": cmd_state(meta)
    elif sys.argv[1] == "prepare": cmd_prepare(meta)
    elif sys.argv[1] == "attach": sys.exit(cmd_attach(meta, sys.argv[3], int(sys.argv[4]) if len(sys.argv) > 4 else 100))
    else: raise SystemExit(__doc__)
