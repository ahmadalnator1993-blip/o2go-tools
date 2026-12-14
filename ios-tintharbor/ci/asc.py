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
if sys.argv[1] == "app-id":
    r = requests.get(A + "/v1/apps", headers=H, params={"filter[bundleId]": sys.argv[2]})
    d = [a for a in r.json().get("data", []) if a["attributes"]["bundleId"] == sys.argv[2]] if r.status_code == 200 else []
    print(d[0]["id"] if d else "")
