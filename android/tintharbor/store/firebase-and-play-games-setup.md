# Tint Harbor: the two steps that need your own accounts

The game already sends its events and has the records screen. Two links need your own Google accounts, so they are yours to switch on.

## 1. Firebase Analytics (see which levels players quit on)

1. Open https://console.firebase.google.com and add a project (or use an existing one).
2. Add an Android app with the package name `com.techevo.tintharbor`.
3. Download the `google-services.json` file it gives you and send it to me.

With that file I add the Firebase library and the Google Services plugin to the build and connect
`Analytics.log()` to Firebase. The game already sends these events:
`level_start`, `level_win`, `level_lose`, `power_used`, `wheel_spin`, `mission_claim`, `album_done`,
`event_done`, `skin_buy`, `photo_level`, `share`, `leaderboard_open`.

## 2. Google Play Games leaderboard

This needs the app to exist in Play Console first.

1. In Play Console, open the app, then Grow users > Play Games Services > Setup and management > Configuration.
2. Create the Play Games project and link the app's signing key there.
3. Under Leaderboards, add one called "Stars" (higher is better).
4. Send me the Games project ID (a number) and the leaderboard ID (starts with `Cgk...`).

With those I add the Play Games library, sign players in, send their total stars on every win and open the
leaderboard from the Records screen. Until then the button shows a short note.
