# Reads App Store Connect state with the repo's API key. Prints no secret values.
import os, re, time, textwrap, jwt, requests
def present(v): return "set (%d chars)" % len(os.environ.get(v, "")) if os.environ.get(v) else "MISSING"
for v in ["ASC_KEY_ID", "ASC_ISSUER_ID", "ASC_KEY_P8", "APPLE_TEAM_ID"]:
    print(v, present(v))
body = re.sub(r'-----[A-Z ]*-----|\s', '', os.environ.get('ASC_KEY_P8', ''))
pem = "-----BEGIN PRIVATE KEY-----\n" + "\n".join(textwrap.wrap(body, 64)) + "\n-----END PRIVATE KEY-----\n"
tok = jwt.encode({"iss": os.environ['ASC_ISSUER_ID'], "iat": int(time.time()), "exp": int(time.time()) + 900, "aud": "appstoreconnect-v1"},
                 pem, algorithm="ES256", headers={"kid": os.environ['ASC_KEY_ID'], "typ": "JWT"})
H = {"Authorization": "Bearer " + tok}
A = "https://api.appstoreconnect.apple.com"
def get(path, **p):
    r = requests.get(A + path, headers=H, params=p)
    print("GET", path, r.status_code)
    if r.status_code != 200: print("  ", r.text[:400])
    return r.json() if r.status_code == 200 else {}
apps = get("/v1/apps", limit=50)
for a in apps.get("data", []):
    at = a["attributes"]; print("  app:", a["id"], at.get("bundleId"), "|", at.get("name"), "|", at.get("sku"), "|", at.get("primaryLocale"))
b = get("/v1/bundleIds", limit=100)
for d in b.get("data", []):
    at = d["attributes"]; print("  bundle:", d["id"], at.get("identifier"), at.get("platform"), at.get("seedId"))
c = get("/v1/certificates", limit=50)
for d in c.get("data", []):
    at = d["attributes"]; print("  cert:", at.get("certificateType"), at.get("displayName"), at.get("expirationDate"))
u = get("/v1/users", limit=10)
for d in u.get("data", []):
    at = d["attributes"]; print("  user roles:", at.get("roles"))
ident = "com.techevo.tintharbor"
if not any(d["attributes"]["identifier"] == ident for d in b.get("data", [])):
    r = requests.post(A + "/v1/bundleIds", headers=H, json={"data": {"type": "bundleIds", "attributes": {"identifier": ident, "name": "Tint Harbor", "platform": "IOS"}}})
    print("register", ident, r.status_code, r.text[:400])
else:
    print("bundle exists", ident)
