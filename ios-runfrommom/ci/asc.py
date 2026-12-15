# Small App Store Connect helper used by CI. Prints no secret values.
# usage: asc.py app-id <bundle id>   -> prints the App Store Connect app id, or nothing when there is no app record yet
import os, re, sys, time, textwrap, jwt, requests
A = "https://api.appstoreconnect.apple.com"
def token():
    body = re.sub(r'-----[A-Z ]*-----|\s', '', os.environ['ASC_KEY_P8'])
    pem = "-----BEGIN PRIVATE KEY-----\n" + "\n".join(textwrap.wrap(body, 64)) + "\n-----END PRIVATE KEY-----\n"
    return jwt.encode({"iss": os.environ['ASC_ISSUER_ID'], "iat": int(time.time()), "exp": int(time.time()) + 900, "aud": "appstoreconnect-v1"},
                      pem, algorithm="ES256", headers={"kid": os.environ['ASC_KEY_ID'], "typ": "JWT"})
H = {"Authorization": "Bearer " + token()}
if sys.argv[1] == "ensure-bundle":
    # asc.py ensure-bundle <bundle id> <name>: registers the app id with Apple once, so "New App" can offer it.
    bid, name = sys.argv[2], sys.argv[3]
    r = requests.get(A + "/v1/bundleIds", headers=H, params={"filter[identifier]": bid})
    if any(d["attributes"]["identifier"] == bid for d in r.json().get("data", [])): print("bundle id already registered", bid)
    else:
        r = requests.post(A + "/v1/bundleIds", headers=H, json={"data": {"type": "bundleIds", "attributes": {"identifier": bid, "name": name, "platform": "IOS"}}})
        print("register bundle id", bid, r.status_code, "" if r.status_code < 300 else r.text[:300])
if sys.argv[1] == "app-id":
    r = requests.get(A + "/v1/apps", headers=H, params={"filter[bundleId]": sys.argv[2]})
    d = [a for a in r.json().get("data", []) if a["attributes"]["bundleId"] == sys.argv[2]] if r.status_code == 200 else []
    print(d[0]["id"] if d else "")

# ---------------------------------------------------------------------------------------------
# asc.py setup <bundle id> <listing.json> <screenshots dir> <iap review png>
# Fills the App Store listing that can be set by API, step by step, and says what each step did.
# It never submits anything for review, and leaves age rating, app privacy, review contact and agreements alone.
import hashlib, json, glob
def req(method, path, **kw):
    r = requests.request(method, path if path.startswith("http") else A + path, headers=H, **kw)
    return r
def ok(r, what):
    good = r.status_code < 300
    print(("OK  " if good else "ERR ") + what, r.status_code, "" if good else r.text[:300].replace("\n", " "))
    return r.json() if good and r.text else {}
def upload(ops, data):
    for op in ops:
        o, n = op["offset"], op["length"]
        h = {x["name"]: x["value"] for x in op.get("requestHeaders", [])}
        requests.request(op["method"], op["url"], headers=h, data=data[o:o + n]).raise_for_status()

if sys.argv[1] == "setup":
    bundle, listing, shots_dir, review_png = sys.argv[2:6]
    L = json.load(open(listing))
    apps = req("GET", "/v1/apps", params={"filter[bundleId]": bundle}).json().get("data", [])
    if not apps: print("no app record yet"); sys.exit(0)
    app = apps[0]["id"]; print("app", app)

    # app info: subtitle, privacy URL, category
    infos = req("GET", f"/v1/apps/{app}/appInfos").json().get("data", [])
    info = next((i for i in infos if i["attributes"].get("appStoreState") not in ("READY_FOR_SALE", "REPLACED_WITH_NEW_INFO")), infos[0] if infos else None)
    if info:
        ok(req("PATCH", f"/v1/appInfos/{info['id']}", json={"data": {"type": "appInfos", "id": info["id"], "relationships": {
            "primaryCategory": {"data": {"type": "appCategories", "id": "GAMES"}},
            "primarySubcategoryOne": {"data": {"type": "appCategories", "id": L["subcats"][0]}},
            "primarySubcategoryTwo": {"data": {"type": "appCategories", "id": L["subcats"][1]}}}}}), "category Games > " + ", ".join(L["subcats"]))
        ilocs = req("GET", f"/v1/appInfos/{info['id']}/appInfoLocalizations").json().get("data", [])
        for loc in ilocs:
            T = L.get(loc["attributes"]["locale"], L)
            ok(req("PATCH", f"/v1/appInfoLocalizations/{loc['id']}", json={"data": {"type": "appInfoLocalizations", "id": loc["id"],
                "attributes": {"subtitle": T.get("subtitle", L["subtitle"]), "privacyPolicyUrl": L["privacyUrl"]}}}), "subtitle + privacy URL " + loc["attributes"]["locale"])
        for lc in [k for k in L if k[:2] == "ar" and isinstance(L[k], dict)]:
            if not any(l["attributes"]["locale"] == lc for l in ilocs):
                ok(req("POST", "/v1/appInfoLocalizations", json={"data": {"type": "appInfoLocalizations", "attributes": {"locale": lc,
                    "name": L[lc]["name"], "subtitle": L[lc]["subtitle"], "privacyPolicyUrl": L["privacyUrl"]},
                    "relationships": {"appInfo": {"data": {"type": "appInfos", "id": info["id"]}}}}}), "add language " + lc)

    # version 1.0 text
    vers = req("GET", f"/v1/apps/{app}/appStoreVersions", params={"filter[platform]": "IOS"}).json().get("data", [])
    ver = next((v for v in vers if v["attributes"]["appStoreState"] in ("PREPARE_FOR_SUBMISSION", "DEVELOPER_REJECTED", "REJECTED", "METADATA_REJECTED")), None)
    if not ver:
        ver = ok(req("POST", "/v1/appStoreVersions", json={"data": {"type": "appStoreVersions", "attributes": {"platform": "IOS", "versionString": "1.0.0"},
            "relationships": {"app": {"data": {"type": "apps", "id": app}}}}}), "create version 1.0.0").get("data")
    if ver and ver["attributes"]["versionString"] != "1.0.0" and ver["attributes"]["appStoreState"] == "PREPARE_FOR_SUBMISSION":
        ok(req("PATCH", f"/v1/appStoreVersions/{ver['id']}", json={"data": {"type": "appStoreVersions", "id": ver["id"],
            "attributes": {"versionString": "1.0.0"}}}), "version number 1.0.0 (same as the build)")
    if ver:
        print("version", ver["attributes"]["versionString"], ver["attributes"]["appStoreState"])
        locs = req("GET", f"/v1/appStoreVersions/{ver['id']}/appStoreVersionLocalizations").json().get("data", [])
        for lc in [k for k in L if k[:2] == "ar" and isinstance(L[k], dict)]:
            if not any(l["attributes"]["locale"] == lc for l in locs):
                d = ok(req("POST", "/v1/appStoreVersionLocalizations", json={"data": {"type": "appStoreVersionLocalizations", "attributes": {"locale": lc},
                    "relationships": {"appStoreVersion": {"data": {"type": "appStoreVersions", "id": ver["id"]}}}}}), "add version language " + lc).get("data")
                if d: locs.append(d)
        for loc in locs:
            lc = loc["attributes"]["locale"]; T = L.get(lc, L)
            ok(req("PATCH", f"/v1/appStoreVersionLocalizations/{loc['id']}", json={"data": {"type": "appStoreVersionLocalizations", "id": loc["id"], "attributes": {
                "description": T["description"], "keywords": T["keywords"], "promotionalText": T["promotionalText"], "supportUrl": L["supportUrl"]}}}),
               "description, keywords, support URL " + lc)
            shots_here = shots_dir + ("/ar" if lc[:2] == "ar" else "/en")
            # iPhone 6.7-inch screenshots, only when the set is still empty
            sets = req("GET", f"/v1/appStoreVersionLocalizations/{loc['id']}/appScreenshotSets").json().get("data", [])
            s67 = next((s for s in sets if s["attributes"]["screenshotDisplayType"] == "APP_IPHONE_67"), None)
            if not s67:
                s67 = ok(req("POST", "/v1/appScreenshotSets", json={"data": {"type": "appScreenshotSets", "attributes": {"screenshotDisplayType": "APP_IPHONE_67"},
                    "relationships": {"appStoreVersionLocalization": {"data": {"type": "appStoreVersionLocalizations", "id": loc["id"]}}}}}), "screenshot set 6.7in").get("data")
            have = req("GET", f"/v1/appScreenshotSets/{s67['id']}/appScreenshots").json().get("data", []) if s67 else []
            if s67 and not have:
                for f in sorted(glob.glob(shots_here + "/*.png"))[:10]:
                    data = open(f, "rb").read()
                    sh = ok(req("POST", "/v1/appScreenshots", json={"data": {"type": "appScreenshots", "attributes": {"fileName": os.path.basename(f), "fileSize": len(data)},
                        "relationships": {"appScreenshotSet": {"data": {"type": "appScreenshotSets", "id": s67["id"]}}}}}), "reserve " + os.path.basename(f)).get("data")
                    if not sh: continue
                    upload(sh["attributes"]["uploadOperations"], data)
                    ok(req("PATCH", f"/v1/appScreenshots/{sh['id']}", json={"data": {"type": "appScreenshots", "id": sh["id"],
                        "attributes": {"uploaded": True, "sourceFileChecksum": hashlib.md5(data).hexdigest()}}}), "upload " + os.path.basename(f))
            else:
                print("screenshots already there:", len(have))

    terrs = []
    # price: free, in every territory
    if not req("GET", f"/v1/apps/{app}/appPriceSchedule").json().get("data"):
        pts = req("GET", f"/v1/apps/{app}/appPricePoints", params={"filter[territory]": "USA", "limit": 200}).json().get("data", [])
        free = next((p for p in pts if float(p["attributes"]["customerPrice"]) == 0), None)
        if free:
            ok(req("POST", "/v1/appPriceSchedules", json={"data": {"type": "appPriceSchedules", "relationships": {
                "app": {"data": {"type": "apps", "id": app}}, "baseTerritory": {"data": {"type": "territories", "id": "USA"}},
                "manualPrices": {"data": [{"type": "appPrices", "id": "${p0}"}]}}},
                "included": [{"type": "appPrices", "id": "${p0}", "attributes": {"startDate": None},
                              "relationships": {"appPricePoint": {"data": {"type": "appPricePoints", "id": free["id"]}}}}]}), "price Free")
    else:
        print("price already set")
    r = req("GET", f"/v1/apps/{app}/appAvailabilityV2")
    url = "/v1/territories?limit=200"
    while url:
        j = req("GET", url).json(); terrs += [t["id"] for t in j.get("data", [])]; url = j.get("links", {}).get("next")
    if r.status_code != 200 or not r.json().get("data"):
        ok(req("POST", "/v2/appAvailabilities", json={"data": {"type": "appAvailabilities", "attributes": {"availableInNewTerritories": True},
            "relationships": {"app": {"data": {"type": "apps", "id": app}},
                              "territoryAvailabilities": {"data": [{"type": "territoryAvailabilities", "id": f"${{t{i}}}"} for i in range(len(terrs))]}}},
            "included": [{"type": "territoryAvailabilities", "id": f"${{t{i}}}", "attributes": {"available": True},
                          "relationships": {"territory": {"data": {"type": "territories", "id": t}}}} for i, t in enumerate(terrs)]}), f"available in {len(terrs)} countries")
    else:
        print("availability already set")

    # in-app purchases
    have = {i["attributes"]["productId"]: i["id"] for i in req("GET", f"/v1/apps/{app}/inAppPurchasesV2", params={"limit": 50}).json().get("data", [])}
    shot = open(review_png, "rb").read()
    for p in L["iaps"]:
        pid = L["prefix"] + p["sku"]
        if not p.get("price"): print("WAIT  no price yet for", pid, "(not created)"); continue
        iid = have.get(pid)
        if not iid:
            d = ok(req("POST", "/v2/inAppPurchases", json={"data": {"type": "inAppPurchases", "attributes": {
                "name": p["name"], "productId": pid, "inAppPurchaseType": p["type"], "familySharable": False,
                "reviewNote": L.get("iapNote", "Open the Shop from the home screen to see this item.")},
                "relationships": {"app": {"data": {"type": "apps", "id": app}}}}}), "create IAP " + pid).get("data")
            if not d: continue
            iid = d["id"]
            ok(req("POST", "/v1/inAppPurchaseLocalizations", json={"data": {"type": "inAppPurchaseLocalizations",
                "attributes": {"locale": "en-US", "name": p["name"], "description": p["desc"]},
                "relationships": {"inAppPurchaseV2": {"data": {"type": "inAppPurchases", "id": iid}}}}}), "  text")
            pts = req("GET", f"/v2/inAppPurchases/{iid}/pricePoints", params={"filter[territory]": "USA", "limit": 8000}).json().get("data", [])
            pp = next((x for x in pts if x["attributes"]["customerPrice"] in (p["price"], p["price"] + "0")), None)
            if pp:
                ok(req("POST", "/v1/inAppPurchasePriceSchedules", json={"data": {"type": "inAppPurchasePriceSchedules", "relationships": {
                    "inAppPurchase": {"data": {"type": "inAppPurchases", "id": iid}}, "baseTerritory": {"data": {"type": "territories", "id": "USA"}},
                    "manualPrices": {"data": [{"type": "inAppPurchasePrices", "id": "${p0}"}]}}},
                    "included": [{"type": "inAppPurchasePrices", "id": "${p0}", "attributes": {"startDate": None},
                                  "relationships": {"inAppPurchasePricePoint": {"data": {"type": "inAppPurchasePricePoints", "id": pp["id"]}}}}]}), "  price $" + p["price"])
            else:
                print("ERR   no USD price point", p["price"])
            ok(req("POST", "/v1/inAppPurchaseAvailabilities", json={"data": {"type": "inAppPurchaseAvailabilities", "attributes": {"availableInNewTerritories": True},
                "relationships": {"inAppPurchase": {"data": {"type": "inAppPurchases", "id": iid}}, "availableTerritories": {"data": [
                    {"type": "territories", "id": t} for t in (terrs or ["USA"])]}}}}), "  availability")
            s = ok(req("POST", "/v1/inAppPurchaseAppStoreReviewScreenshots", json={"data": {"type": "inAppPurchaseAppStoreReviewScreenshots",
                "attributes": {"fileName": "shop.png", "fileSize": len(shot)},
                "relationships": {"inAppPurchaseV2": {"data": {"type": "inAppPurchases", "id": iid}}}}}), "  review screenshot").get("data")
            if s:
                upload(s["attributes"]["uploadOperations"], shot)
                ok(req("PATCH", f"/v1/inAppPurchaseAppStoreReviewScreenshots/{s['id']}", json={"data": {"type": "inAppPurchaseAppStoreReviewScreenshots", "id": s["id"],
                    "attributes": {"uploaded": True, "sourceFileChecksum": hashlib.md5(shot).hexdigest()}}}), "  review screenshot uploaded")
        else:
            print("IAP exists", pid)
        st = req("GET", f"/v2/inAppPurchases/{iid}").json().get("data", {}).get("attributes", {}).get("state")
        print("  state", pid, st)

    # builds that reached App Store Connect
    for b in req("GET", "/v1/builds", params={"filter[app]": app, "sort": "-uploadedDate", "limit": 5}).json().get("data", []):
        a = b["attributes"]; print("build", a.get("version"), a.get("processingState"), a.get("uploadedDate"))

# ---------------------------------------------------------------------------------------------
# asc.py attach <bundle id> <build number>: wait until that build is processed, then put it on the 1.0.0 version.
if sys.argv[1] == "attach":
    bundle, num = sys.argv[2], sys.argv[3]
    app = req("GET", "/v1/apps", params={"filter[bundleId]": bundle}).json()["data"][0]["id"]
    b = None
    for i in range(60):
        H["Authorization"] = "Bearer " + token()
        bs = req("GET", "/v1/builds", params={"filter[app]": app, "filter[version]": num, "limit": 5}).json().get("data", [])
        st = bs[0]["attributes"]["processingState"] if bs else "not there yet"
        print(time.strftime("%H:%M:%S"), "build", num, st, flush=True)
        if st == "VALID": b = bs[0]; break
        if st in ("FAILED", "INVALID"): sys.exit(1)
        time.sleep(30)
    if not b: print("build not processed yet; attach it on the next run"); sys.exit(0)
    vers = req("GET", f"/v1/apps/{app}/appStoreVersions", params={"filter[platform]": "IOS"}).json().get("data", [])
    ver = next((v for v in vers if v["attributes"]["appStoreState"] in ("PREPARE_FOR_SUBMISSION", "DEVELOPER_REJECTED", "REJECTED", "METADATA_REJECTED")), None)
    if ver:
        ok(req("PATCH", f"/v1/appStoreVersions/{ver['id']}/relationships/build", json={"data": {"type": "builds", "id": b["id"]}}),
           f"build {num} put on version {ver['attributes']['versionString']}")
