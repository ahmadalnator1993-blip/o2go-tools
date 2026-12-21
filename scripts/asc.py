"""App Store Connect helper (runs in CI with the API key secrets). Usage: asc.py <info|meta|shots|subs|price> """
import time, base64, hashlib, json, os, re, sys, textwrap, time
import jwt, requests
body = re.sub(r'-----[A-Z ]*-----|\s', '', os.environ['ASC_KEY_P8'])
pem = "-----BEGIN PRIVATE KEY-----\n" + "\n".join(textwrap.wrap(body, 64)) + "\n-----END PRIVATE KEY-----\n"
def tok():
    now = int(time.time())
    return jwt.encode({"iss": os.environ['ASC_ISSUER_ID'], "iat": now, "exp": now + 1100, "aud": "appstoreconnect-v1"},
                      pem, algorithm="ES256", headers={"kid": os.environ['ASC_KEY_ID'], "typ": "JWT"})
API = "https://api.appstoreconnect.apple.com"
def call(method, path, payload=None, params=None, quiet=False):
    url = path if path.startswith("http") else API + path
    r = requests.request(method, url, headers={"Authorization": "Bearer " + tok(), "Content-Type": "application/json"},
                         json=payload, params=params)
    if r.status_code >= 300:
        if not quiet: print("!!", method, path, r.status_code, r.text[:700])
        return None
    return r.json() if r.text else {}
def get(path, **p): return call("GET", path, params=p or None)
PRIV = "https://ahmadalnator1993-blip.github.io/o2go-tools/%s/privacy.html"
APPS = {
 "tt": dict(bundle="com.ahmad.trusttalk", dir="tt", privacy=PRIV % "trusttalk",
   en=dict(name="TrustTalk Teleprompter", subtitle="Read your script while filming",
     keywords="teleprompter,script,selfie,video,reels,autocue,prompter,camera,filters,beauty,vlog,creator,record",
     promo="Read your script right next to the lens and film confident 9:16 videos in one take.",
     desc="""TrustTalk is a teleprompter camera for creators. Paste your script, hit record, and read it right next to the lens while you film a vertical 9:16 video - so you look at the camera, not at your notes.

WHAT YOU GET
- Scrolling script beside the lens, with adjustable text size, speed and height
- Countdown, pause and resume while recording
- Live looks: cinematic, warm, golden hour, studio, film, black and white and more
- Beauty tools with face tracking: foundation, eyes, jaw, teeth and under-eye
- Studio voice effects and one-tap sound effects
- Mirror, grid, zoom and brightness controls
- Up to 4K recording, saved straight to your Photos

TRUSTTALK PRO
Pro unlocks every look, the full beauty tools, all voice effects, and removes ads and the watermark. Your first two Pro videos are free.

Pro is an auto-renewing subscription (monthly or yearly). Payment is charged to your Apple Account at confirmation of purchase. The subscription renews automatically unless cancelled at least 24 hours before the end of the current period. Manage or cancel any time in your Apple Account settings.

Privacy Policy: https://ahmadalnator1993-blip.github.io/o2go-tools/trusttalk/privacy.html
Terms of Use (EULA): https://www.apple.com/legal/internet-services/itunes/dev/stdeula/"""),
   ar=dict(name="TrustTalk Teleprompter", subtitle="اقرأ كلامك وإنت بتصوّر",
     keywords="برومبتر,تلقين,سكربت,سيلفي,فيديو,ريلز,كاميرا,فلاتر,تجميل,تصوير,صانع محتوى,تسجيل",
     promo="اقرأ كلامك جنب العدسة وصوّر فيديو 9:16 بثقة من أول مرة.",
     desc="""TrustTalk كاميرا مع برومبتر لصنّاع المحتوى. الصق كلامك، اكبس تسجيل، واقرأه جنب العدسة وإنت بتصوّر فيديو طولي 9:16 - فبتضل عينك على الكاميرا مش على الورقة.

شو فيه
- كلام بيتحرك جنب العدسة، مع تحكم بحجم الخط والسرعة والارتفاع
- عدّ تنازلي وإيقاف مؤقت وتكملة أثناء التسجيل
- فلاتر مباشرة: سينمائي، دافي، ساعة ذهبية، ستوديو، فيلم، أبيض وأسود وغيرها
- أدوات تجميل مع لقط الوجه: فاونديشن، عيون، فك، أسنان وإخفاء الهالات
- مؤثرات صوت ستوديو ومؤثرات صوتية بكبسة
- مراية، شبكة، زوم وإضاءة
- تسجيل لحد 4K وحفظ مباشر على الصور

TrustTalk Pro
Pro بيفتح كل الفلاتر وأدوات التجميل الكاملة وكل مؤثرات الصوت، وبيشيل الإعلانات والعلامة المائية. أول فيديوهين Pro مجاناً.

Pro اشتراك بيتجدد تلقائياً (شهري أو سنوي). الدفع من حساب Apple عند تأكيد الشراء، والاشتراك بيتجدد تلقائياً إلا إذا انلغى قبل 24 ساعة على الأقل من نهاية الفترة. بتقدر تدير أو تلغي الاشتراك بأي وقت من إعدادات حساب Apple.

سياسة الخصوصية: https://ahmadalnator1993-blip.github.io/o2go-tools/trusttalk/privacy.html
شروط الاستخدام: https://www.apple.com/legal/internet-services/itunes/dev/stdeula/"""),
   group="TrustTalk Pro", subs=[("com.ahmad.trusttalk.monthly", "TrustTalk Pro Monthly", "ONE_MONTH", "6.99", "Pro شهري"), ("com.ahmad.trusttalk.yearly", "TrustTalk Pro Yearly", "ONE_YEAR", "39.99", "Pro سنوي")],
   subdesc="All looks, beauty tools, no ads", subdesc_ar="كل الفلاتر والتجميل وبدون إعلانات"),
 "cap": dict(bundle="com.ahmad.ttcaptions", dir="cap", privacy=PRIV % "captions",
   en=dict(name="TrustTalk Captions", subtitle="Auto captions for your videos",
     keywords="captions,subtitles,auto,translate,video,reels,speech,text,transcribe,karaoke,creator,arabic",
     promo="Turn your speech into animated captions, in any language, right on your phone.",
     desc="""TrustTalk Captions writes your words on your videos automatically. Record or pick a video, tap once, and your speech becomes animated word-by-word captions - then translate them into another language if you want.

WHAT YOU GET
- Automatic speech-to-text that runs on your phone - your video never leaves your device
- Word-by-word animated captions you can edit
- Translate captions into 30+ languages (Arabic, English, Hindi, French, Spanish and more)
- Modern fonts, colors, positions and caption styles
- Export in high quality, ready for Reels, TikTok and Shorts

TRUSTTALK CAPTIONS PRO
Pro unlocks all caption styles and fonts, longer videos, and removes the watermark.

Pro is an auto-renewing subscription (monthly or yearly). Payment is charged to your Apple Account at confirmation of purchase. The subscription renews automatically unless cancelled at least 24 hours before the end of the current period. Manage or cancel any time in your Apple Account settings.

Privacy Policy: https://ahmadalnator1993-blip.github.io/o2go-tools/captions/privacy.html
Terms of Use (EULA): https://www.apple.com/legal/internet-services/itunes/dev/stdeula/"""),
   ar=dict(name="TrustTalk Captions", subtitle="كابشن تلقائي لفيديوهاتك",
     keywords="كابشن,ترجمة,تلقائي,فيديو,ريلز,كلام,نص,تفريغ,صانع محتوى,عربي,تيك توك",
     promo="حوّل كلامك لكابشن متحرك، بأي لغة، على تلفونك مباشرة.",
     desc="""TrustTalk Captions بيكتب كلامك على فيديوهاتك تلقائياً. صوّر أو اختار فيديو، اكبس مرة وحدة، وكلامك بيصير كابشن متحرك كلمة كلمة - وبعدها ترجمه للغة ثانية إذا بدك.

شو فيه
- تحويل الكلام لكتابة تلقائياً على تلفونك - الفيديو ما بيطلع من جهازك
- كابشن متحرك كلمة كلمة وبتقدر تعدّله
- ترجمة الكابشن لأكثر من 30 لغة (عربي، إنجليزي، هندي، فرنسي، إسباني وغيرها)
- خطوط عصرية وألوان ومواقع وستايلات للكابشن
- تصدير بجودة عالية جاهز للريلز وتيك توك وشورتس

TrustTalk Captions Pro
Pro بيفتح كل ستايلات وخطوط الكابشن وفيديوهات أطول، وبيشيل العلامة المائية.

Pro اشتراك بيتجدد تلقائياً (شهري أو سنوي). الدفع من حساب Apple عند تأكيد الشراء، والاشتراك بيتجدد تلقائياً إلا إذا انلغى قبل 24 ساعة على الأقل من نهاية الفترة. بتقدر تدير أو تلغي الاشتراك بأي وقت من إعدادات حساب Apple.

سياسة الخصوصية: https://ahmadalnator1993-blip.github.io/o2go-tools/captions/privacy.html
شروط الاستخدام: https://www.apple.com/legal/internet-services/itunes/dev/stdeula/"""),
   group="Captions Pro", subs=[("com.ahmad.ttcaptions.monthly", "Captions Pro Monthly", "ONE_MONTH", "9.99", "Pro شهري"), ("com.ahmad.ttcaptions.yearly", "Captions Pro Yearly", "ONE_YEAR", "59.99", "Pro سنوي")],
   subdesc="All caption styles, no watermark", subdesc_ar="كل ستايلات الكابشن وبدون علامة"),
}
def app_ids(a):
    app = get("/v1/apps", **{"filter[bundleId]": a["bundle"]})["data"][0]
    info = get(f"/v1/apps/{app['id']}/appInfos")["data"][0]
    ver = get(f"/v1/apps/{app['id']}/appStoreVersions")["data"][0]
    return app, info, ver
def cmd_info():
    for k, a in APPS.items():
        app, info, ver = app_ids(a)
        print(k, app["id"], "info", info["attributes"].get("state") or info["attributes"].get("appStoreState"), "ver", ver["attributes"]["versionString"], ver["attributes"].get("appStoreState"))
        il = get(f"/v1/appInfos/{info['id']}/appInfoLocalizations")["data"]
        print("  infoLoc", [(x["attributes"]["locale"], x["attributes"]["name"], x["attributes"].get("subtitle")) for x in il])
        vl = get(f"/v1/appStoreVersions/{ver['id']}/appStoreVersionLocalizations")["data"]
        print("  verLoc", [(x["attributes"]["locale"], len(x["attributes"].get("description") or "")) for x in vl])
        g = get(f"/v1/apps/{app['id']}/subscriptionGroups", include="subscriptions")
        print("  groups", [(x["attributes"]["referenceName"]) for x in g["data"]], [(x["attributes"]["productId"], x["attributes"]["state"]) for x in g.get("included", [])])
        b = get(f"/v1/builds", **{"filter[app]": app["id"], "limit": 3, "sort": "-uploadedDate"})
        print("  builds", [(x["attributes"]["version"], x["attributes"]["processingState"]) for x in b["data"]])
        ar = call("GET", f"/v1/appInfos/{info['id']}/ageRatingDeclaration")
        if ar: print("  age keys", sorted(ar["data"]["attributes"].keys()))
def cmd_meta():
    for k, a in APPS.items():
        app, info, ver = app_ids(a)
        call("PATCH", f"/v1/apps/{app['id']}", {"data": {"type": "apps", "id": app["id"], "attributes": {"contentRightsDeclaration": "DOES_NOT_USE_THIRD_PARTY_CONTENT"}}})
        call("PATCH", f"/v1/appInfos/{info['id']}", {"data": {"type": "appInfos", "id": info["id"], "relationships": {"primaryCategory": {"data": {"type": "appCategories", "id": "PHOTO_AND_VIDEO"}}, "secondaryCategory": {"data": {"type": "appCategories", "id": "PRODUCTIVITY"}}}}})
        il = {x["attributes"]["locale"]: x for x in get(f"/v1/appInfos/{info['id']}/appInfoLocalizations")["data"]}
        vl = {x["attributes"]["locale"]: x for x in get(f"/v1/appStoreVersions/{ver['id']}/appStoreVersionLocalizations")["data"]}
        for loc, t in (("en-US", a["en"]), ("ar-SA", a["ar"])):
            ia = {"name": t["name"], "subtitle": t["subtitle"], "privacyPolicyUrl": a["privacy"]}
            if loc in il: r = call("PATCH", f"/v1/appInfoLocalizations/{il[loc]['id']}", {"data": {"type": "appInfoLocalizations", "id": il[loc]["id"], "attributes": ia}})
            else: r = call("POST", "/v1/appInfoLocalizations", {"data": {"type": "appInfoLocalizations", "attributes": dict(ia, locale=loc), "relationships": {"appInfo": {"data": {"type": "appInfos", "id": info["id"]}}}}})
            va = {"description": t["desc"], "keywords": t["keywords"], "supportUrl": a["privacy"], "promotionalText": t["promo"]}
            if loc in vl: r2 = call("PATCH", f"/v1/appStoreVersionLocalizations/{vl[loc]['id']}", {"data": {"type": "appStoreVersionLocalizations", "id": vl[loc]["id"], "attributes": va}})
            else: r2 = call("POST", "/v1/appStoreVersionLocalizations", {"data": {"type": "appStoreVersionLocalizations", "attributes": dict(va, locale=loc), "relationships": {"appStoreVersion": {"data": {"type": "appStoreVersions", "id": ver["id"]}}}}})
            print(k, loc, "info", bool(r), "version", bool(r2))
        r = call("PATCH", f"/v1/appStoreVersions/{ver['id']}", {"data": {"type": "appStoreVersions", "id": ver["id"], "attributes": {"copyright": "2026 Rahaf Daqqah", "releaseType": "AFTER_APPROVAL"}}})
        print(k, "version attrs", bool(r))
def cmd_ipadshots():
    sys.argv.append("ipad"); cmd_shots()
def cmd_shots():
    for k, a in APPS.items():
        app, info, ver = app_ids(a)
        vl = {x["attributes"]["locale"]: x for x in get(f"/v1/appStoreVersions/{ver['id']}/appStoreVersionLocalizations")["data"]}
        for loc, pre in (("en-US", "en"), ("ar-SA", "ar")):
            if loc not in vl: print("no loc", loc); continue
            sets = get(f"/v1/appStoreVersionLocalizations/{vl[loc]['id']}/appScreenshotSets")["data"]
            dtype, fpre = ("APP_IPAD_PRO_3GEN_129", "ipad-") if len(sys.argv) > 2 and sys.argv[2] == "ipad" else ("APP_IPHONE_65", "")
            s = next((x for x in sets if x["attributes"]["screenshotDisplayType"] == dtype), None)
            if s:
                for old in get(f"/v1/appScreenshotSets/{s['id']}/appScreenshots")["data"]: call("DELETE", f"/v1/appScreenshots/{old['id']}")
            else:
                s = call("POST", "/v1/appScreenshotSets", {"data": {"type": "appScreenshotSets", "attributes": {"screenshotDisplayType": dtype}, "relationships": {"appStoreVersionLocalization": {"data": {"type": "appStoreVersionLocalizations", "id": vl[loc]["id"]}}}}})["data"]
            for i in range(1, 5):
                fn = f"ios-store/{a['dir']}/{fpre}{pre}-{i}.jpg"; data = open(fn, "rb").read()
                sh = call("POST", "/v1/appScreenshots", {"data": {"type": "appScreenshots", "attributes": {"fileName": f"{pre}-{i}.jpg", "fileSize": len(data)}, "relationships": {"appScreenshotSet": {"data": {"type": "appScreenshotSets", "id": s["id"]}}}}})
                if not sh: continue
                sh = sh["data"]
                for op in sh["attributes"]["uploadOperations"]:
                    h = {x["name"]: x["value"] for x in op["requestHeaders"]}
                    rr = requests.request(op["method"], op["url"], headers=h, data=data[op["offset"]:op["offset"] + op["length"]])
                    if rr.status_code >= 300: print("upload fail", rr.status_code)
                r = call("PATCH", f"/v1/appScreenshots/{sh['id']}", {"data": {"type": "appScreenshots", "id": sh["id"], "attributes": {"uploaded": True, "sourceFileChecksum": hashlib.md5(data).hexdigest()}}})
                print(k, loc, i, bool(r))
def cmd_subs():
    for k, a in APPS.items():
        app, info, ver = app_ids(a)
        g = get(f"/v1/apps/{app['id']}/subscriptionGroups")["data"]
        grp = next((x for x in g if x["attributes"]["referenceName"] == a["group"]), None)
        if not grp:
            grp = call("POST", "/v1/subscriptionGroups", {"data": {"type": "subscriptionGroups", "attributes": {"referenceName": a["group"]}, "relationships": {"app": {"data": {"type": "apps", "id": app["id"]}}}}})
            if not grp: continue
            grp = grp["data"]
            for loc, nm in (("en-US", a["group"]), ("ar-SA", a["group"])):
                call("POST", "/v1/subscriptionGroupLocalizations", {"data": {"type": "subscriptionGroupLocalizations", "attributes": {"name": nm, "locale": loc}, "relationships": {"subscriptionGroup": {"data": {"type": "subscriptionGroups", "id": grp["id"]}}}}})
        have = {x["attributes"]["productId"]: x for x in get(f"/v1/subscriptionGroups/{grp['id']}/subscriptions")["data"]}
        for lvl, (pid, name, period, price, ar_name) in enumerate(a["subs"], 1):
            s = have.get(pid)
            if not s:
                s = call("POST", "/v1/subscriptions", {"data": {"type": "subscriptions", "attributes": {"name": name, "productId": pid, "subscriptionPeriod": period, "familySharable": False, "groupLevel": 1, "reviewNote": "Unlocks all Pro features. Tap any locked look or the Pro button on the main screen to see the paywall."}, "relationships": {"group": {"data": {"type": "subscriptionGroups", "id": grp["id"]}}}}})
                if not s: continue
                s = s["data"]
                for loc, nm, ds in (("en-US", name, a["subdesc"]), ("ar-SA", ar_name, a["subdesc_ar"])):
                    call("POST", "/v1/subscriptionLocalizations", {"data": {"type": "subscriptionLocalizations", "attributes": {"name": nm, "description": ds, "locale": loc}, "relationships": {"subscription": {"data": {"type": "subscriptions", "id": s["id"]}}}}})
            sid = s["id"]
            # availability: everywhere
            terr = [t["id"] for t in get("/v1/territories", limit=200)["data"]]
            call("POST", "/v1/subscriptionAvailabilities", {"data": {"type": "subscriptionAvailabilities", "attributes": {"availableInNewTerritories": True}, "relationships": {"subscription": {"data": {"type": "subscriptions", "id": sid}}, "availableTerritories": {"data": [{"type": "territories", "id": t} for t in terr]}}}}, quiet=False)
            # price: USA base + Apple's equalized price in every other territory
            pp = None; url = f"/v1/subscriptions/{sid}/pricePoints"; params = {"filter[territory]": "USA", "limit": 200}
            while url and not pp:
                d = call("GET", url, params=params); params = None
                if not d: break
                pp = next((x for x in d["data"] if x["attributes"]["customerPrice"] == price), None)
                url = d.get("links", {}).get("next")
            if not pp: print(k, pid, "price point not found"); continue
            pts = [(pp["id"], "USA")]
            url = f"/v1/subscriptionPricePoints/{pp['id']}/equalizations"; params = {"limit": 200, "include": "territory"}
            while url:
                d = call("GET", url, params=params); params = None
                if not d: break
                pts += [(x["id"], x["relationships"]["territory"]["data"]["id"]) for x in d["data"]]
                url = d.get("links", {}).get("next")
            okc = 0
            for ppid, t in pts:
                r = call("POST", "/v1/subscriptionPrices", {"data": {"type": "subscriptionPrices", "attributes": {"preserveCurrentPrice": False}, "relationships": {"subscription": {"data": {"type": "subscriptions", "id": sid}}, "subscriptionPricePoint": {"data": {"type": "subscriptionPricePoints", "id": ppid}}, "territory": {"data": {"type": "territories", "id": t}}}}}, quiet=okc > 3)
                okc += bool(r)
            print(k, pid, "created; prices set in", okc, "of", len(pts), "territories")

EU = "CHN AUT BEL BGR HRV CYP CZE DNK EST FIN FRA DEU GRC HUN IRL ITA LVA LTU LUX MLT NLD POL PRT ROU SVK SVN ESP SWE".split()
def cmd_ready():
    for k, a in APPS.items():
        app, info, ver = app_ids(a)
        # age rating
        ar = get(f"/v1/appInfos/{info['id']}/ageRatingDeclaration")["data"]
        attrs = {}
        for key, val in ar["attributes"].items():
            if key in ("ageRatingOverride", "ageRatingOverrideV2", "koreaAgeRatingOverride", "kidsAgeBand", "developerAgeRatingInfoUrl", "gracRatingClassificationNumber"): continue
            if key in ("gambling", "lootBox", "unrestrictedWebAccess", "advertising", "healthOrWellnessTopics", "messagingAndChat", "parentalControls", "ageAssurance", "userGeneratedContent", "socialMedia", "sharedLocation", "datingAndRelationships", "socialMediaAgeRestricted"):
                attrs[key] = (key == "advertising" and k == "tt")
            else: attrs[key] = "NONE"
        r = call("PATCH", f"/v1/ageRatingDeclarations/{ar['id']}", {"data": {"type": "ageRatingDeclarations", "id": ar["id"], "attributes": attrs}})
        print(k, "age rating", bool(r))
        # free price
        pp = get(f"/v1/apps/{app['id']}/appPricePoints", **{"filter[territory]": "USA", "limit": 200})["data"]
        free = next((x for x in pp if float(x["attributes"]["customerPrice"]) == 0), None)
        if free:
            r = call("POST", "/v1/appPriceSchedules", {"data": {"type": "appPriceSchedules", "relationships": {"app": {"data": {"type": "apps", "id": app["id"]}}, "baseTerritory": {"data": {"type": "territories", "id": "USA"}}, "manualPrices": {"data": [{"type": "appPrices", "id": "${p}"}]}}},
                 "included": [{"type": "appPrices", "id": "${p}", "attributes": {"startDate": None}, "relationships": {"appPricePoint": {"data": {"type": "appPricePoints", "id": free["id"]}}}}]})
            print(k, "price free", bool(r))
        # availability: everywhere except the EU
        terr = [t["id"] for t in get("/v1/territories", limit=200)["data"]]
        r = call("POST", "/v2/appAvailabilities", {"data": {"type": "appAvailabilities", "attributes": {"availableInNewTerritories": True}, "relationships": {"app": {"data": {"type": "apps", "id": app["id"]}}, "territoryAvailabilities": {"data": [{"type": "territoryAvailabilities", "id": "${%s}" % t} for t in terr]}}},
             "included": [{"type": "territoryAvailabilities", "id": "${%s}" % t, "attributes": {"available": t not in EU}, "relationships": {"territory": {"data": {"type": "territories", "id": t}}}} for t in terr]})
        if r: print(k, "availability created (no EU)")
        else:
            n = 0; url = f"/v2/appAvailabilities/{app['id']}/territoryAvailabilities"; params = {"limit": 200, "include": "territory"}
            while url:
                d = call("GET", url, params=params); params = None
                if not d: break
                for ta in d["data"]:
                    t = ta["relationships"]["territory"]["data"]["id"]; want = t not in EU
                    if ta["attributes"].get("available") != want:
                        n += bool(call("PATCH", f"/v1/territoryAvailabilities/{ta['id']}", {"data": {"type": "territoryAvailabilities", "id": ta["id"], "attributes": {"available": want}}}))
                url = d.get("links", {}).get("next")
            print(k, "availability updated", n)
        # newest valid build -> version
        b = get("/v1/builds", **{"filter[app]": app["id"], "limit": 5, "sort": "-uploadedDate", "filter[processingState]": "VALID"})["data"]
        if b:
            r = call("PATCH", f"/v1/appStoreVersions/{ver['id']}/relationships/build", {"data": {"type": "builds", "id": b[0]["id"]}})
            print(k, "build", b[0]["attributes"]["version"], "attached", r is not None)

def cmd_review():
    for k, a in APPS.items():
        app, info, ver = app_ids(a)
        attrs = {"contactFirstName": "Rahaf", "contactLastName": "Daqqa", "contactPhone": os.environ.get("REVIEW_PHONE", ""), "contactEmail": os.environ.get("REVIEW_EMAIL", ""), "demoAccountRequired": False,
                 "notes": "No account or login is needed. The app works fully offline on device. Pro features are unlocked with the auto-renewable subscriptions in this submission (monthly and yearly); the paywall opens when tapping a locked Pro look/style or the Pro button. Camera and microphone are used only to record the user's own video."}
        rd = call("GET", f"/v1/appStoreVersions/{ver['id']}/appStoreReviewDetail", quiet=True)
        if rd and rd.get("data"): r = call("PATCH", f"/v1/appStoreReviewDetails/{rd['data']['id']}", {"data": {"type": "appStoreReviewDetails", "id": rd["data"]["id"], "attributes": attrs}})
        else: r = call("POST", "/v1/appStoreReviewDetails", {"data": {"type": "appStoreReviewDetails", "attributes": attrs, "relationships": {"appStoreVersion": {"data": {"type": "appStoreVersions", "id": ver["id"]}}}}})
        print(k, "review detail", bool(r))
        data = open(f"ios-store/{a['dir']}/paywall.jpg", "rb").read()
        g = get(f"/v1/apps/{app['id']}/subscriptionGroups")["data"]
        for grp in g:
            for s in get(f"/v1/subscriptionGroups/{grp['id']}/subscriptions")["data"]:
                old = call("GET", f"/v1/subscriptions/{s['id']}/appStoreReviewScreenshot", quiet=True)
                if old and old.get("data"): call("DELETE", f"/v1/subscriptionAppStoreReviewScreenshots/{old['data']['id']}")
                sh = call("POST", "/v1/subscriptionAppStoreReviewScreenshots", {"data": {"type": "subscriptionAppStoreReviewScreenshots", "attributes": {"fileName": "paywall.jpg", "fileSize": len(data)}, "relationships": {"subscription": {"data": {"type": "subscriptions", "id": s["id"]}}}}})
                if not sh: continue
                sh = sh["data"]
                for op in sh["attributes"]["uploadOperations"]:
                    h = {x["name"]: x["value"] for x in op["requestHeaders"]}
                    requests.request(op["method"], op["url"], headers=h, data=data[op["offset"]:op["offset"] + op["length"]])
                r = call("PATCH", f"/v1/subscriptionAppStoreReviewScreenshots/{sh['id']}", {"data": {"type": "subscriptionAppStoreReviewScreenshots", "id": sh["id"], "attributes": {"uploaded": True, "sourceFileChecksum": hashlib.md5(data).hexdigest()}}})
                print(k, s["attributes"]["productId"], "review screenshot", bool(r), "state", s["attributes"]["state"])

def cmd_subsubmit():
    only = sys.argv[2] if len(sys.argv) > 2 else None
    for k, a in APPS.items():
        if only and k != only: continue
        app, info, ver = app_ids(a)
        for grp in get(f"/v1/apps/{app['id']}/subscriptionGroups")["data"]:
            gs = call("POST", "/v1/subscriptionGroupSubmissions", {"data": {"type": "subscriptionGroupSubmissions", "relationships": {"subscriptionGroup": {"data": {"type": "subscriptionGroups", "id": grp["id"]}}}}})
            print(k, "group submission", bool(gs))
            for s in get(f"/v1/subscriptionGroups/{grp['id']}/subscriptions")["data"]:
                r = call("POST", "/v1/subscriptionSubmissions", {"data": {"type": "subscriptionSubmissions", "relationships": {"subscription": {"data": {"type": "subscriptions", "id": s["id"]}}}}})
                s2 = get(f"/v1/subscriptions/{s['id']}")["data"]["attributes"]["state"]
                print(k, s["attributes"]["productId"], "submitted", bool(r), "state", s2)

def cmd_undraft():
    for k, a in APPS.items():
        app, info, ver = app_ids(a)
        rs = get("/v1/reviewSubmissions", **{"filter[app]": app["id"]})["data"]
        for r in rs:
            print(k, "submission", r["id"][:8], r["attributes"]["state"])
            if r["attributes"]["state"] != "READY_FOR_REVIEW": continue
            for it in get(f"/v1/reviewSubmissions/{r['id']}/items")["data"]:
                print("  remove item", call("DELETE", f"/v1/reviewSubmissionItems/{it['id']}") is not None)

def cmd_st():
    for b in ("com.ahmad.trusttalk", "com.ahmad.ttcaptions", "com.techevo.tintharbor", "com.techevo.runfromyourmom"):
        try:
            r = get("/v1/apps", **{"filter[bundleId]": b})["data"]
            if not r: print(b, "not found"); continue
            vs = get(f"/v1/apps/{r[0]['id']}/appStoreVersions")["data"]
            print(b, r[0]["attributes"]["name"], [(v["attributes"]["versionString"], v["attributes"].get("appStoreState")) for v in vs[:2]])
        except Exception as e: print(b, "err", e)
def cmd_mkt():
    url = "https://ahmadalnator1993-blip.github.io"
    for b in ("com.ahmad.trusttalk", "com.techevo.tintharbor"):
        app = get("/v1/apps", **{"filter[bundleId]": b})["data"][0]
        ver = get(f"/v1/apps/{app['id']}/appStoreVersions")["data"][0]
        for x in get(f"/v1/appStoreVersions/{ver['id']}/appStoreVersionLocalizations")["data"]:
            r = call("PATCH", f"/v1/appStoreVersionLocalizations/{x['id']}", {"data": {"type": "appStoreVersionLocalizations", "id": x["id"], "attributes": {"marketingUrl": url}}})
            print(b, ver["attributes"].get("appStoreState"), x["attributes"]["locale"], "was", x["attributes"].get("marketingUrl"), "ok", bool(r))
MKT = "https://ahmadalnator1993-blip.github.io"
def _mkt(ver, tag, extra=None):
    for x in get(f"/v1/appStoreVersions/{ver['id']}/appStoreVersionLocalizations")["data"]:
        at = {"marketingUrl": MKT}
        if extra: at["whatsNew"] = extra.get(x["attributes"]["locale"], extra["en-US"])
        r = call("PATCH", f"/v1/appStoreVersionLocalizations/{x['id']}", {"data": {"type": "appStoreVersionLocalizations", "id": x["id"], "attributes": at}})
        print(tag, ver["attributes"]["versionString"], ver["attributes"].get("appStoreState"), x["attributes"]["locale"], "ok", bool(r))
def cmd_mkt2():
    for b in ("com.ahmad.ttcaptions", "com.techevo.runfromyourmom"):
        app = get("/v1/apps", **{"filter[bundleId]": b})["data"][0]
        _mkt(get(f"/v1/apps/{app['id']}/appStoreVersions")["data"][0], b)
def cmd_tt12():
    app = get("/v1/apps", **{"filter[bundleId]": "com.ahmad.trusttalk"})["data"][0]
    vs = get(f"/v1/apps/{app['id']}/appStoreVersions")["data"]
    ver = [v for v in vs if v["attributes"]["versionString"] == "1.2.0"]
    if ver: ver = ver[0]
    else:
        ver = call("POST", "/v1/appStoreVersions", {"data": {"type": "appStoreVersions", "attributes": {"platform": "IOS", "versionString": "1.2.0", "releaseType": "AFTER_APPROVAL"}, "relationships": {"app": {"data": {"type": "apps", "id": app["id"]}}}}})
        if not ver: return
        ver = ver["data"]
    print("version", ver["attributes"]["versionString"], ver["attributes"].get("appStoreState"))
    b = [x for x in get("/v1/builds", **{"filter[app]": app["id"], "limit": 10, "sort": "-uploadedDate"})["data"] if x["attributes"]["version"] == "47"][0]
    print("build 47", b["attributes"]["processingState"], "attached", call("PATCH", f"/v1/appStoreVersions/{ver['id']}/relationships/build", {"data": {"type": "builds", "id": b["id"]}}) is not None)
    _mkt(ver, "tt", {"en-US": "New: Voice Follow. The script scrolls while you speak and pauses when you stop. Plus fixes and smoother performance.", "ar-SA": "جديد: التمرير بالصوت. النص بيمشي وإنت بتحكي وبيوقف لما تسكت. مع إصلاحات وأداء أنعم."})
    if len(sys.argv) > 2 and sys.argv[2] == "submit":
        rs = [r for r in get("/v1/reviewSubmissions", **{"filter[app]": app["id"]})["data"] if r["attributes"]["state"] == "READY_FOR_REVIEW"]
        sub = rs[0] if rs else call("POST", "/v1/reviewSubmissions", {"data": {"type": "reviewSubmissions", "attributes": {"platform": "IOS"}, "relationships": {"app": {"data": {"type": "apps", "id": app["id"]}}}}})["data"]
        it = call("POST", "/v1/reviewSubmissionItems", {"data": {"type": "reviewSubmissionItems", "relationships": {"reviewSubmission": {"data": {"type": "reviewSubmissions", "id": sub["id"]}}, "appStoreVersion": {"data": {"type": "appStoreVersions", "id": ver["id"]}}}}})
        print("item", bool(it))
        if it:
            r = call("PATCH", f"/v1/reviewSubmissions/{sub['id']}", {"data": {"type": "reviewSubmissions", "id": sub["id"], "attributes": {"submitted": True}}})
            print("submitted", bool(r), r and r["data"]["attributes"]["state"])
def cmd_tt13():
    app = get("/v1/apps", **{"filter[bundleId]": "com.ahmad.trusttalk"})["data"][0]
    vs = get(f"/v1/apps/{app['id']}/appStoreVersions")["data"]
    ver = [v for v in vs if v["attributes"]["versionString"] == "1.3.0"]
    if ver: ver = ver[0]
    else:
        ver = call("POST", "/v1/appStoreVersions", {"data": {"type": "appStoreVersions", "attributes": {"platform": "IOS", "versionString": "1.3.0", "releaseType": "AFTER_APPROVAL"}, "relationships": {"app": {"data": {"type": "apps", "id": app["id"]}}}}})
        if not ver: return
        ver = ver["data"]
    print("version", ver["attributes"]["versionString"], ver["attributes"].get("appStoreState"))
    b = [x for x in get("/v1/builds", **{"filter[app]": app["id"], "limit": 10, "sort": "-uploadedDate"})["data"] if x["attributes"]["version"] == "53"][0]
    print("build 53", b["attributes"]["processingState"], "attached", call("PATCH", f"/v1/appStoreVersions/{ver['id']}/relationships/build", {"data": {"type": "builds", "id": b["id"]}}) is not None)
    _mkt(ver, "tt", {"en-US": "New privacy settings button, plus fixes and smoother performance.", "ar-SA": "زر جديد لإعدادات الخصوصية، مع إصلاحات وأداء أنعم."})
def cmd_tt14():
    app = get("/v1/apps", **{"filter[bundleId]": "com.ahmad.trusttalk"})["data"][0]
    vs = get(f"/v1/apps/{app['id']}/appStoreVersions")["data"]
    ver = [v for v in vs if v["attributes"]["versionString"] == "1.4.0"]
    if ver: ver = ver[0]
    else:
        ver = call("POST", "/v1/appStoreVersions", {"data": {"type": "appStoreVersions", "attributes": {"platform": "IOS", "versionString": "1.4.0", "releaseType": "AFTER_APPROVAL"}, "relationships": {"app": {"data": {"type": "apps", "id": app["id"]}}}}})
        if not ver: return
        ver = ver["data"]
    print("version", ver["attributes"]["versionString"], ver["attributes"].get("appStoreState"))
    bs = [x for x in get("/v1/builds", **{"filter[app]": app["id"], "limit": 10, "sort": "-uploadedDate"})["data"] if x["attributes"]["version"] == sys.argv[2]]
    if not bs: print("build", sys.argv[2], "not visible yet"); return
    b = bs[0]
    print("build", sys.argv[2], b["attributes"]["processingState"], "attached", call("PATCH", f"/v1/appStoreVersions/{ver['id']}/relationships/build", {"data": {"type": "builds", "id": b["id"]}}) is not None)
    _mkt(ver, "tt", {"en-US": "Fixes and smoother performance.", "ar-SA": "إصلاحات وأداء أنعم."})
def cmd_ttname():
    # Arabic store name with the search word in it
    app = get("/v1/apps", **{"filter[bundleId]": "com.ahmad.trusttalk"})["data"][0]
    for info in get(f"/v1/apps/{app['id']}/appInfos")["data"]:
        st = info["attributes"].get("state") or info["attributes"].get("appStoreState")
        for x in get(f"/v1/appInfos/{info['id']}/appInfoLocalizations")["data"]:
            if x["attributes"]["locale"] != "ar-SA": continue
            r = call("PATCH", f"/v1/appInfoLocalizations/{x['id']}", {"data": {"type": "appInfoLocalizations", "id": x["id"], "attributes": {"name": "TrustTalk: برومبتر وكاميرا"}}})
            print("info", st, "ar name ->", bool(r))
def cmd_rs():
    # read-only: review submissions + version/build states for Captions
    app = get("/v1/apps", **{"filter[bundleId]": "com.ahmad.ttcaptions"})["data"][0]
    for r in get("/v1/reviewSubmissions", **{"filter[app]": app["id"], "limit": 20})["data"]:
        a = r["attributes"]; print("submission", r["id"], a.get("state"), a.get("submittedDate"), a.get("platform"))
        d = call("GET", f"/v1/reviewSubmissions/{r['id']}/items", quiet=True)
        for it in (d or {}).get("data", []): print("   item", it["attributes"].get("state"), [k for k, v in it.get("relationships", {}).items() if v.get("data")])
    for v in get(f"/v1/apps/{app['id']}/appStoreVersions")["data"]:
        a = v["attributes"]; print("version", a["versionString"], a.get("appStoreState"), a.get("appVersionState"), a.get("createdDate"))
        b = call("GET", f"/v1/appStoreVersions/{v['id']}/build", quiet=True)
        if b and b.get("data"): print("   build", b["data"]["attributes"].get("version"), b["data"]["attributes"].get("processingState"), "expired", b["data"]["attributes"].get("expired"))
def cmd_th():
    a = {"bundle": "com.techevo.tintharbor"}
    app, info, ver = app_ids(a)
    ar = get(f"/v1/appInfos/{info['id']}/ageRatingDeclaration")["data"]; attrs = {}
    for key, val in ar["attributes"].items():
        if key in ("ageRatingOverride", "ageRatingOverrideV2", "koreaAgeRatingOverride", "kidsAgeBand", "developerAgeRatingInfoUrl", "gracRatingClassificationNumber"): continue
        if key in ("gambling", "lootBox", "unrestrictedWebAccess", "advertising", "healthOrWellnessTopics", "messagingAndChat", "parentalControls", "ageAssurance", "userGeneratedContent", "socialMedia", "sharedLocation", "datingAndRelationships", "socialMediaAgeRestricted"):
            attrs[key] = (key == "advertising")
        else: attrs[key] = "NONE"
    print("age rating", bool(call("PATCH", f"/v1/ageRatingDeclarations/{ar['id']}", {"data": {"type": "ageRatingDeclarations", "id": ar["id"], "attributes": attrs}})))
    n = 0; url = f"/v2/appAvailabilities/{app['id']}/territoryAvailabilities"; params = {"limit": 200, "include": "territory"}
    while url:
        d = call("GET", url, params=params); params = None
        if not d: break
        for ta in d["data"]:
            t = ta["relationships"]["territory"]["data"]["id"]; want = t not in EU
            if ta["attributes"].get("available") != want:
                n += bool(call("PATCH", f"/v1/territoryAvailabilities/{ta['id']}", {"data": {"type": "territoryAvailabilities", "id": ta["id"], "attributes": {"available": want}}}))
        url = d.get("links", {}).get("next")
    print("availability updated", n)
    print("copyright", bool(call("PATCH", f"/v1/appStoreVersions/{ver['id']}", {"data": {"type": "appStoreVersions", "id": ver["id"], "attributes": {"copyright": "2026 Rahaf Daqqah", "releaseType": "AFTER_APPROVAL"}}})))
    attrs = {"contactFirstName": "Rahaf", "contactLastName": "Daqqa", "demoAccountRequired": False,
             "notes": "No account or login is needed. Tint Harbor is an offline color-sorting puzzle game. The in-app purchases are in the Shop (the cart button on the home screen): a one-time No Ads pass and two coin packs. Ads are shown through Google AdMob."}
    rd = call("GET", f"/v1/appStoreVersions/{ver['id']}/appStoreReviewDetail", quiet=True)
    if rd and rd.get("data"): r = call("PATCH", f"/v1/appStoreReviewDetails/{rd['data']['id']}", {"data": {"type": "appStoreReviewDetails", "id": rd["data"]["id"], "attributes": attrs}})
    else: r = call("POST", "/v1/appStoreReviewDetails", {"data": {"type": "appStoreReviewDetails", "attributes": attrs, "relationships": {"appStoreVersion": {"data": {"type": "appStoreVersions", "id": ver["id"]}}}}})
    print("review detail", bool(r))
def cmd_th2():
    a = {"bundle": "com.techevo.tintharbor"}
    app, info, ver = app_ids(a)
    pp = get(f"/v1/apps/{app['id']}/appPricePoints", **{"filter[territory]": "USA", "limit": 200})["data"]
    free = next((x for x in pp if float(x["attributes"]["customerPrice"]) == 0), None)
    r = call("POST", "/v1/appPriceSchedules", {"data": {"type": "appPriceSchedules", "relationships": {"app": {"data": {"type": "apps", "id": app["id"]}}, "baseTerritory": {"data": {"type": "territories", "id": "USA"}}, "manualPrices": {"data": [{"type": "appPrices", "id": "${p}"}]}}},
         "included": [{"type": "appPrices", "id": "${p}", "attributes": {"startDate": None}, "relationships": {"appPricePoint": {"data": {"type": "appPricePoints", "id": free["id"]}}}}]})
    print("price free", bool(r))
    print("content rights", bool(call("PATCH", f"/v1/apps/{app['id']}", {"data": {"type": "apps", "id": app["id"], "attributes": {"contentRightsDeclaration": "DOES_NOT_USE_THIRD_PARTY_CONTENT"}}})))
    for loc in get(f"/v1/appStoreVersions/{ver['id']}/appStoreVersionLocalizations")["data"]:
        sets = get(f"/v1/appStoreVersionLocalizations/{loc['id']}/appScreenshotSets")["data"]
        s = next((x for x in sets if x["attributes"]["screenshotDisplayType"] == "APP_IPAD_PRO_3GEN_129"), None)
        if s:
            for old in get(f"/v1/appScreenshotSets/{s['id']}/appScreenshots")["data"]: call("DELETE", f"/v1/appScreenshots/{old['id']}")
        else:
            s = call("POST", "/v1/appScreenshotSets", {"data": {"type": "appScreenshotSets", "attributes": {"screenshotDisplayType": "APP_IPAD_PRO_3GEN_129"}, "relationships": {"appStoreVersionLocalization": {"data": {"type": "appStoreVersionLocalizations", "id": loc["id"]}}}}})["data"]
        for i in range(1, 6):
            data = open(f"ios-store/th/ipad-{i}.jpg", "rb").read()
            sh = call("POST", "/v1/appScreenshots", {"data": {"type": "appScreenshots", "attributes": {"fileName": f"ipad-{i}.jpg", "fileSize": len(data)}, "relationships": {"appScreenshotSet": {"data": {"type": "appScreenshotSets", "id": s["id"]}}}}})
            if not sh: continue
            sh = sh["data"]
            for op in sh["attributes"]["uploadOperations"]:
                h = {x["name"]: x["value"] for x in op["requestHeaders"]}
                requests.request(op["method"], op["url"], headers=h, data=data[op["offset"]:op["offset"] + op["length"]])
            r = call("PATCH", f"/v1/appScreenshots/{sh['id']}", {"data": {"type": "appScreenshots", "id": sh["id"], "attributes": {"uploaded": True, "sourceFileChecksum": hashlib.md5(data).hexdigest()}}})
            print(loc["attributes"]["locale"], "ipad", i, bool(r))
def cmd_rfm():
    a = {"bundle": "com.techevo.runfromyourmom"}
    app, info, ver = app_ids(a)
    n = 0; url = f"/v2/appAvailabilities/{app['id']}/territoryAvailabilities"; params = {"limit": 200, "include": "territory"}
    while url:
        d = call("GET", url, params=params); params = None
        if not d: break
        for ta in d["data"]:
            t = ta["relationships"]["territory"]["data"]["id"]; want = t not in EU
            if ta["attributes"].get("available") != want:
                n += bool(call("PATCH", f"/v1/territoryAvailabilities/{ta['id']}", {"data": {"type": "territoryAvailabilities", "id": ta["id"], "attributes": {"available": want}}}))
        url = d.get("links", {}).get("next")
    print("availability updated", n)
    print("copyright", bool(call("PATCH", f"/v1/appStoreVersions/{ver['id']}", {"data": {"type": "appStoreVersions", "id": ver["id"], "attributes": {"copyright": "2026 Rahaf Daqqah"}}})))
    pp = get(f"/v1/apps/{app['id']}/appPricePoints", **{"filter[territory]": "USA", "limit": 200})["data"]
    free = next((x for x in pp if float(x["attributes"]["customerPrice"]) == 0), None)
    r = call("POST", "/v1/appPriceSchedules", {"data": {"type": "appPriceSchedules", "relationships": {"app": {"data": {"type": "apps", "id": app["id"]}}, "baseTerritory": {"data": {"type": "territories", "id": "USA"}}, "manualPrices": {"data": [{"type": "appPrices", "id": "${p}"}]}}},
         "included": [{"type": "appPrices", "id": "${p}", "attributes": {"startDate": None}, "relationships": {"appPricePoint": {"data": {"type": "appPricePoints", "id": free["id"]}}}}]})
    print("price free", bool(r))
    for loc in get(f"/v1/appStoreVersions/{ver['id']}/appStoreVersionLocalizations")["data"]:
        sets = get(f"/v1/appStoreVersionLocalizations/{loc['id']}/appScreenshotSets")["data"]
        print(loc["attributes"]["locale"], "sets", [x["attributes"]["screenshotDisplayType"] for x in sets])
        s = next((x for x in sets if x["attributes"]["screenshotDisplayType"] == "APP_IPAD_PRO_3GEN_129"), None)
        if s:
            for old in get(f"/v1/appScreenshotSets/{s['id']}/appScreenshots")["data"]: call("DELETE", f"/v1/appScreenshots/{old['id']}")
        else:
            s = call("POST", "/v1/appScreenshotSets", {"data": {"type": "appScreenshotSets", "attributes": {"screenshotDisplayType": "APP_IPAD_PRO_3GEN_129"}, "relationships": {"appStoreVersionLocalization": {"data": {"type": "appStoreVersionLocalizations", "id": loc["id"]}}}}})["data"]
        for i in range(1, 6):
            data = open(f"ios-store/rfm/ipad-{i}.jpg", "rb").read()
            sh = call("POST", "/v1/appScreenshots", {"data": {"type": "appScreenshots", "attributes": {"fileName": f"ipad-{i}.jpg", "fileSize": len(data)}, "relationships": {"appScreenshotSet": {"data": {"type": "appScreenshotSets", "id": s["id"]}}}}})
            if not sh: continue
            sh = sh["data"]
            for op in sh["attributes"]["uploadOperations"]:
                h = {x["name"]: x["value"] for x in op["requestHeaders"]}
                requests.request(op["method"], op["url"], headers=h, data=data[op["offset"]:op["offset"] + op["length"]])
            r = call("PATCH", f"/v1/appScreenshots/{sh['id']}", {"data": {"type": "appScreenshots", "id": sh["id"], "attributes": {"uploaded": True, "sourceFileChecksum": hashlib.md5(data).hexdigest()}}})
            print(loc["attributes"]["locale"], "ipad", i, bool(r))
NOADS = {"tt": ("com.ahmad.trusttalk.noads", "TrustTalk No Ads"), "cap": ("com.ahmad.ttcaptions.noads", "Captions No Ads")}
def cmd_noads():
    only = sys.argv[2] if len(sys.argv) > 2 else None
    for k, a in APPS.items():
        if only and k != only: continue
        pid, name = NOADS[k]
        app, info, ver = app_ids(a)
        grp = next(x for x in get(f"/v1/apps/{app['id']}/subscriptionGroups")["data"] if x["attributes"]["referenceName"] == a["group"])
        have = {x["attributes"]["productId"]: x for x in get(f"/v1/subscriptionGroups/{grp['id']}/subscriptions")["data"]}
        s = have.get(pid)
        if s: print(k, pid, "already exists", s["attributes"]["state"]); continue
        s = call("POST", "/v1/subscriptions", {"data": {"type": "subscriptions", "attributes": {"name": name, "productId": pid, "subscriptionPeriod": "ONE_MONTH", "familySharable": False, "groupLevel": 2, "reviewNote": "Lower tier than Pro: only removes the banner ads, no Pro features. It is the small button under the Pro plans on the paywall (tap the Pro button on the main screen)."}, "relationships": {"group": {"data": {"type": "subscriptionGroups", "id": grp["id"]}}}}})
        if not s: continue
        sid = s["data"]["id"]
        for loc, nm, ds in (("en-US", "No Ads", "Removes the ads. No Pro features."), ("ar-SA", "بدون إعلانات", "بيشيل الإعلانات بس")):
            call("POST", "/v1/subscriptionLocalizations", {"data": {"type": "subscriptionLocalizations", "attributes": {"name": nm, "description": ds, "locale": loc}, "relationships": {"subscription": {"data": {"type": "subscriptions", "id": sid}}}}})
        terr = [t["id"] for t in get("/v1/territories", limit=200)["data"]]
        call("POST", "/v1/subscriptionAvailabilities", {"data": {"type": "subscriptionAvailabilities", "attributes": {"availableInNewTerritories": True}, "relationships": {"subscription": {"data": {"type": "subscriptions", "id": sid}}, "availableTerritories": {"data": [{"type": "territories", "id": t} for t in terr]}}}}, quiet=False)
        pp = None; url = f"/v1/subscriptions/{sid}/pricePoints"; params = {"filter[territory]": "USA", "limit": 200}
        while url and not pp:
            d = call("GET", url, params=params); params = None
            if not d: break
            pp = next((x for x in d["data"] if x["attributes"]["customerPrice"] == "0.99"), None)
            url = d.get("links", {}).get("next")
        if not pp: print(k, pid, "price point not found"); continue
        pts = [(pp["id"], "USA")]
        url = f"/v1/subscriptionPricePoints/{pp['id']}/equalizations"; params = {"limit": 200, "include": "territory"}
        while url:
            d = call("GET", url, params=params); params = None
            if not d: break
            pts += [(x["id"], x["relationships"]["territory"]["data"]["id"]) for x in d["data"]]
            url = d.get("links", {}).get("next")
        okc = 0
        for ppid, t in pts:
            r = call("POST", "/v1/subscriptionPrices", {"data": {"type": "subscriptionPrices", "attributes": {"preserveCurrentPrice": False}, "relationships": {"subscription": {"data": {"type": "subscriptions", "id": sid}}, "subscriptionPricePoint": {"data": {"type": "subscriptionPricePoints", "id": ppid}}, "territory": {"data": {"type": "territories", "id": t}}}}}, quiet=okc > 3)
            okc += bool(r)
        print(k, pid, "created; prices set in", okc, "of", len(pts), "territories")
NOTES = {
"tt": """No account, login or sign-up exists in this app. Nothing to delete, no user-generated content shared with others.

PURPOSE AND AUDIENCE: TrustTalk Teleprompter is a teleprompter + selfie camera for people who film talking videos (Reels, TikTok, YouTube Shorts): creators, small-business owners, teachers. Problem solved: speaking to the camera without forgetting the words. The script scrolls next to the lens while the app records, with optional beauty and colour filters.

HOW TO USE: 1) Open the app. 2) Type or paste a few lines in the script box (sample text is already there). 3) Tap "Open camera" and allow camera and microphone. 4) Tap the record button, read the scrolling text, tap again to stop. 5) On the result screen tap Save (saves to Photos) or Share. No sample files or credentials are needed.

EXTERNAL SERVICES: Google AdMob (banner and rewarded ads for free users, with Google UMP consent and the App Tracking Transparency prompt). Apple StoreKit for subscriptions. Apple Vision (on device) for face landmarks used by the beauty filters. No servers of our own: scripts and videos stay on the device. No AI services, no analytics SDK besides AdMob.

REGIONS: The app works the same in every region. Interface languages: English and Arabic (plus the system language where translated).

REGULATED CONTENT: None. No third-party protected material.

IN-APP PURCHASES (auto-renewable subscriptions, group "TrustTalk Pro"): TrustTalk Pro Monthly and TrustTalk Pro Yearly unlock 4K and 60 fps recording, the newer colour filters, jaw / teeth / under-eye beauty tools, extra voice effects, removal of the TrustTalk watermark, no 2-minute length limit and no ads. "No Ads" (monthly, lower level in the same group) only removes the ads. Free users can also watch a rewarded ad to unlock one Pro feature for a single video. To see the paywall: tap the PRO button at the top of the first screen, or tap any locked filter.""",
"cap": """No account, login or sign-up exists in this app. Nothing to delete, no user-generated content shared with others.

PURPOSE AND AUDIENCE: TrustTalk Captions adds animated word-by-word captions to a video. It is for people who post short talking videos (Reels, TikTok, Shorts) and want captions without typing them. Problem solved: most viewers watch muted, and writing captions by hand is slow.

HOW TO USE: 1) Open the app and tap "Choose video", pick any short video with speech from Photos. 2) Pick the spoken language and tap the button to create captions; speech is transcribed on the device. 3) Edit any word, pick a ready-made look or a style, font, colours and position. 4) Tap Export; the captioned video is saved to Photos. Any short video with speech works as a sample; no credentials needed.

EXTERNAL SERVICES: Speech recognition runs on device (Whisper model bundled/downloaded once, and Apple Speech). Optional caption translation uses Google ML Kit on-device translation (language packs are downloaded from Google). Google AdMob (banner, interstitial after export, rewarded) for free users, with Google UMP consent and the App Tracking Transparency prompt. Apple StoreKit for subscriptions. No servers of our own: videos never leave the device.

REGIONS: The app works the same in every region. Interface languages: English and Arabic.

REGULATED CONTENT: None. No third-party protected material; bundled fonts are open-licensed (SIL OFL).

IN-APP PURCHASES (auto-renewable subscriptions, group "Captions Pro"): Captions Pro Monthly and Captions Pro Yearly unlock the premium caption styles and fonts, remove the watermark, remove the 60-second limit for free videos and remove ads. "No Ads" (monthly, lower level in the same group) only removes the ads. Free users can also watch a rewarded ad to export one video with a Pro look. To see the paywall: pick any style marked PRO, or export a video longer than 60 seconds.""",
"th": """No account, login or sign-up exists in this game. Nothing to delete, no user-generated content.

PURPOSE AND AUDIENCE: Tint Harbor is a casual offline colour-sorting puzzle game for a general audience. The player sorts coloured cargo into matching groups to clear each level.

HOW TO USE: Open the game and tap Play; tap a stack to pick the top piece and tap another stack to drop it, until every stack holds one colour. Coins earned in levels pay for hints and undo. No credentials or sample files needed.

EXTERNAL SERVICES: Google AdMob rewarded ads (the player chooses to watch an ad for a hint or coins), with Google UMP consent and the App Tracking Transparency prompt. Apple StoreKit for in-app purchases. No servers of our own, no analytics SDK besides AdMob, no AI services. Progress is stored on the device.

REGIONS: The game works the same in every region.

REGULATED CONTENT: None. All artwork and sounds are original; no third-party protected material.

IN-APP PURCHASES: "No-Ads Pass" (non-consumable) removes ads permanently. "Bag of coins" and "Chest of coins" (consumables) add in-game coins used for hints and undo. They are in the Shop: tap the cart button on the home screen.""",
}
def _ids(k):
    return app_ids(APPS[k]) if k in APPS else app_ids({"bundle": "com.techevo.tintharbor"})
def cmd_notes():
    for k in ("tt", "cap", "th"):
        app, info, ver = _ids(k)
        rd = call("GET", f"/v1/appStoreVersions/{ver['id']}/appStoreReviewDetail", quiet=True)
        r = rd and rd.get("data") and call("PATCH", f"/v1/appStoreReviewDetails/{rd['data']['id']}", {"data": {"type": "appStoreReviewDetails", "id": rd["data"]["id"], "attributes": {"notes": NOTES[k]}}})
        print(k, "notes", len(NOTES[k]), bool(r), ver["attributes"].get("versionString"), ver["attributes"].get("appStoreState"))
def cmd_noadsshot():
    for k in ("tt", "cap"):
        a = APPS[k]; app, info, ver = app_ids(a)
        data = open(f"ios-store/{a['dir']}/paywall-noads.jpg", "rb").read()
        for grp in get(f"/v1/apps/{app['id']}/subscriptionGroups")["data"]:
            for s in get(f"/v1/subscriptionGroups/{grp['id']}/subscriptions")["data"]:
                if s["attributes"]["productId"] != NOADS[k][0]: continue
                old = call("GET", f"/v1/subscriptions/{s['id']}/appStoreReviewScreenshot", quiet=True)
                if old and old.get("data"): call("DELETE", f"/v1/subscriptionAppStoreReviewScreenshots/{old['data']['id']}")
                sh = call("POST", "/v1/subscriptionAppStoreReviewScreenshots", {"data": {"type": "subscriptionAppStoreReviewScreenshots", "attributes": {"fileName": "paywall.jpg", "fileSize": len(data)}, "relationships": {"subscription": {"data": {"type": "subscriptions", "id": s["id"]}}}}})
                if not sh: continue
                sh = sh["data"]
                for op in sh["attributes"]["uploadOperations"]:
                    h = {x["name"]: x["value"] for x in op["requestHeaders"]}
                    requests.request(op["method"], op["url"], headers=h, data=data[op["offset"]:op["offset"] + op["length"]])
                call("PATCH", f"/v1/subscriptionAppStoreReviewScreenshots/{sh['id']}", {"data": {"type": "subscriptionAppStoreReviewScreenshots", "id": sh["id"], "attributes": {"uploaded": True, "sourceFileChecksum": hashlib.md5(data).hexdigest()}}})
                time.sleep(8)
                print(k, s["attributes"]["productId"], "state", get(f"/v1/subscriptions/{s['id']}")["data"]["attributes"]["state"])
def cmd_ver11():
    """rename the rejected 1.0 to 1.1.0 and attach the newest valid 1.1.0 build"""
    for k in ("tt", "cap"):
        app, info, ver = app_ids(APPS[k])
        r = call("PATCH", f"/v1/appStoreVersions/{ver['id']}", {"data": {"type": "appStoreVersions", "id": ver["id"], "attributes": {"versionString": "1.1.0"}}})
        b = [x for x in get("/v1/builds", **{"filter[app]": app["id"], "limit": 10, "sort": "-uploadedDate"})["data"] if x["attributes"]["processingState"] == "VALID"][0]
        r2 = call("PATCH", f"/v1/appStoreVersions/{ver['id']}/relationships/build", {"data": {"type": "builds", "id": b["id"]}})
        print(k, "version 1.1.0", bool(r), "build", b["attributes"]["version"], "attached", r2 is not None)
def cmd_thbeta():
    app, info, ver = _ids("th")
    tt, _, _ = app_ids(APPS["tt"])
    g0 = get(f"/v1/apps/{tt['id']}/betaGroups")["data"]
    testers = []
    for g in g0: testers += get(f"/v1/betaGroups/{g['id']}/betaTesters")["data"]
    print("existing testers", [(t["attributes"].get("firstName"), t["attributes"].get("inviteType")) for t in testers])
    gs = get(f"/v1/apps/{app['id']}/betaGroups")["data"]
    g = next((x for x in gs if x["attributes"]["name"] == "Team"), None)
    if not g:
        g = call("POST", "/v1/betaGroups", {"data": {"type": "betaGroups", "attributes": {"name": "Team", "isInternalGroup": True, "hasAccessToAllBuilds": True}, "relationships": {"app": {"data": {"type": "apps", "id": app["id"]}}}}})
        g = g and g["data"]
    print("group", bool(g))
    if g and testers:
        r = call("POST", f"/v1/betaGroups/{g['id']}/relationships/betaTesters", {"data": [{"type": "betaTesters", "id": t["id"]} for t in testers]})
        print("testers added", r is not None, len(testers))
def cmd_setbuild():
    k, want = sys.argv[2].split(":"); a = APPS[k]
    app, info, ver = app_ids(a)
    b = get("/v1/builds", **{"filter[app]": app["id"], "limit": 10, "sort": "-uploadedDate"})["data"]
    b = [x for x in b if x["attributes"]["version"] == want][0]
    r = call("PATCH", f"/v1/appStoreVersions/{ver['id']}/relationships/build", {"data": {"type": "builds", "id": b["id"]}})
    print(k, "build", want, b["attributes"]["processingState"], "attached", r is not None, ver["attributes"].get("appStoreState"))
def cmd_kw():
    a = APPS["tt"]
    app = get("/v1/apps", **{"filter[bundleId]": a["bundle"]})["data"][0]
    for v in get(f"/v1/apps/{app['id']}/appStoreVersions")["data"][:3]:
        print("ver", v["attributes"]["versionString"], v["attributes"].get("appStoreState"))
        for x in get(f"/v1/appStoreVersions/{v['id']}/appStoreVersionLocalizations")["data"]:
            k = x["attributes"].get("keywords") or ""
            print("  ", x["attributes"]["locale"], len(k), k)
globals()["cmd_" + sys.argv[1]]()
