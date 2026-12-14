"""Create (or clean up) a temporary App Store distribution certificate + profile via the App Store Connect API.
create: reads dist.csr, writes dist.cer and profile.mobileprovision, remembers ids in ids.txt
cleanup: deletes the profile and revokes the certificate listed in ids.txt"""
import base64, os, re, sys, textwrap, time
import jwt, requests as _rq
class requests:  # every call: 60s timeout, 4 tries (a silent network stall once hung the CI job)
    @staticmethod
    def _do(m, *a, **k):
        k.setdefault("timeout", 60); err = None
        for i in range(4):
            try: return getattr(_rq, m)(*a, **k)
            except _rq.RequestException as e: err = e; print("retry", m, type(e).__name__, flush=True); time.sleep(5)
        raise err
    get = staticmethod(lambda *a, **k: requests._do("get", *a, **k))
    post = staticmethod(lambda *a, **k: requests._do("post", *a, **k))
    delete = staticmethod(lambda *a, **k: requests._do("delete", *a, **k))
body = re.sub(r'-----[A-Z ]*-----|\s', '', open(os.environ['KEYFILE']).read())
pem = "-----BEGIN PRIVATE KEY-----\n" + "\n".join(textwrap.wrap(body, 64)) + "\n-----END PRIVATE KEY-----\n"
now = int(time.time())
tok = jwt.encode({"iss": os.environ['ASC_ISSUER_ID'], "iat": now, "exp": now + 1200, "aud": "appstoreconnect-v1"},
                 pem, algorithm="ES256", headers={"kid": os.environ['ASC_KEY_ID'], "typ": "JWT"})
H = {"Authorization": "Bearer " + tok, "Content-Type": "application/json"}
API = "https://api.appstoreconnect.apple.com/v1/"
def ok(r):
    if r.status_code >= 300: print(r.status_code, r.text[:800]); sys.exit(1)
    return r.json() if r.text else {}
if sys.argv[1] == "create":
    csr = open("dist.csr").read()
    c = ok(requests.post(API + "certificates", headers=H, json={"data": {"type": "certificates",
           "attributes": {"certificateType": "DISTRIBUTION", "csrContent": csr}}}))["data"]
    open("dist.cer", "wb").write(base64.b64decode(c["attributes"]["certificateContent"]))
    bid = os.environ["BUNDLE_ID"]
    b = ok(requests.get(API + "bundleIds", headers=H, params={"filter[identifier]": bid}))["data"]
    b = [x for x in b if x["attributes"]["identifier"] == bid][0]
    p = ok(requests.post(API + "profiles", headers=H, json={"data": {"type": "profiles",
           "attributes": {"name": "CI AppStore %s %d" % (bid, now), "profileType": "IOS_APP_STORE"},
           "relationships": {"bundleId": {"data": {"type": "bundleIds", "id": b["id"]}},
                             "certificates": {"data": [{"type": "certificates", "id": c["id"]}]}}}}))["data"]
    open("profile.mobileprovision", "wb").write(base64.b64decode(p["attributes"]["profileContent"]))
    open("ids.txt", "w").write(c["id"] + " " + p["id"])
    print("cert", c["id"], "profile", p["id"])
else:
    cid, pid = open("ids.txt").read().split()
    requests.delete(API + "profiles/" + pid, headers=H)
    requests.delete(API + "certificates/" + cid, headers=H)
    print("cleaned up")
