#!/usr/bin/env python3
"""Generate / refresh the Android WebView project for an app described by apps/<short>/app.json.

Usage: python3 apps/tools/gen_android.py <short> [<short> ...]

Writes android/<short>/ (gradle files, manifest, strings, Java shell from apps/tools/template/java,
adaptive + legacy launcher icons rendered from apps/<short>/icon.svg). The web UI itself lives in
android/<short>/app/src/main/assets/ and is never touched by this script.
"""
import json, os, re, shutil, sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
TPL = os.path.join(ROOT, 'apps', 'tools', 'template')
TEST = {  # Google's public test IDs — safe to tap, never paid
    'app': 'ca-app-pub-3940256099942544~3347511713',
    'banner': 'ca-app-pub-3940256099942544/9214589741',
    'interstitial': 'ca-app-pub-3940256099942544/1033173712',
}


def w(path, text):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, 'w', encoding='utf-8') as f:
        f.write(text)


def xml_esc(s):
    return s.replace('&', '&amp;').replace('<', '&lt;').replace('>', '&gt;').replace("'", "\\'").replace('"', '\\"')


def gen(short):
    cfg = json.load(open(os.path.join(ROOT, 'apps', short, 'app.json'), encoding='utf-8'))
    pkg = cfg['package']
    out = os.path.join(ROOT, 'android', short)
    app = os.path.join(out, 'app')
    real = cfg.get('admob') or {}
    rel = {k: real.get(k) or TEST[k] for k in TEST}
    rel_note = '// Real AdMob IDs for ' + cfg['name_en'] if real.get('app') else \
        '// TODO before Play release: real AdMob IDs not created yet — release still uses TEST IDs (see apps/REGISTRY.md).'

    w(os.path.join(out, 'settings.gradle'),
      "pluginManagement { repositories { google(); mavenCentral(); gradlePluginPortal() } }\n"
      "dependencyResolutionManagement { repositories { google(); mavenCentral() } }\n"
      f'rootProject.name = "{cfg["name_en"]}"\ninclude \':app\'\n')
    w(os.path.join(out, 'build.gradle'), "plugins { id 'com.android.application' version '8.9.1' apply false }\n")
    w(os.path.join(out, 'gradle.properties'), "android.useAndroidX=true\norg.gradle.jvmargs=-Xmx2g\n")
    w(os.path.join(out, '.gitignore'), ".gradle/\nbuild/\napp/build/\nlocal.properties\n*.jks\n*.keystore\n")

    w(os.path.join(app, 'build.gradle'), f"""plugins {{ id 'com.android.application' }}
android {{
    namespace '{pkg}'
    compileSdk 36
    defaultConfig {{
        applicationId "{pkg}"
        minSdk 26
        targetSdk 36
        versionCode {cfg['versionCode']}
        versionName "{cfg['versionName']}"
    }}
    buildTypes {{
        // Debug builds (test APK) always use Google's TEST ads so taps never count as invalid traffic.
        debug {{
            manifestPlaceholders = [admobAppId: '{TEST['app']}']
            buildConfigField 'String', 'AD_BANNER', '"{TEST['banner']}"'
            buildConfigField 'String', 'AD_INTERSTITIAL', '"{TEST['interstitial']}"'
        }}
        {rel_note}
        release {{
            minifyEnabled true
            shrinkResources true
            proguardFiles getDefaultProguardFile('proguard-android-optimize.txt'), 'proguard-rules.pro'
            manifestPlaceholders = [admobAppId: '{rel['app']}']
            buildConfigField 'String', 'AD_BANNER', '"{rel['banner']}"'
            buildConfigField 'String', 'AD_INTERSTITIAL', '"{rel['interstitial']}"'
        }}
    }}
    buildFeatures {{ buildConfig true }}
    compileOptions {{ sourceCompatibility JavaVersion.VERSION_17; targetCompatibility JavaVersion.VERSION_17 }}
}}

dependencies {{
    implementation 'androidx.webkit:webkit:1.13.0'
    implementation 'androidx.core:core:1.16.0'
    implementation 'com.google.android.gms:play-services-ads:23.6.0'
    implementation 'com.google.android.ump:user-messaging-platform:3.1.0'
    implementation 'com.android.billingclient:billing:8.0.0'
}}
""")
    w(os.path.join(app, 'proguard-rules.pro'), f"""# WebView JS bridge: keep methods called from index.html
-keepattributes JavascriptInterface,*Annotation*,Signature,InnerClasses,EnclosingMethod
-keepclassmembers class * {{ @android.webkit.JavascriptInterface <methods>; }}
-keep class {pkg}.MainActivity$Bridge {{ *; }}
-keep class {pkg}.Extras {{ *; }}
-dontwarn com.google.android.gms.**
""")

    perms = ['android.permission.INTERNET', 'android.permission.ACCESS_NETWORK_STATE'] + cfg.get('permissions', [])
    perm_xml = '\n'.join(f'    <uses-permission android:name="{p}"/>' for p in perms)
    w(os.path.join(app, 'src/main/AndroidManifest.xml'), f"""<?xml version="1.0" encoding="utf-8"?>
<manifest xmlns:android="http://schemas.android.com/apk/res/android">
{perm_xml}
{cfg.get('manifest_extra_top', '')}
    <application android:label="@string/app_name" android:icon="@mipmap/ic_launcher" android:roundIcon="@mipmap/ic_launcher"
        android:theme="@style/AppTheme" android:supportsRtl="true" android:allowBackup="true">
        <!-- AdMob App ID: test ID in debug, release ID in release (see build.gradle) -->
        <meta-data android:name="com.google.android.gms.ads.APPLICATION_ID" android:value="${{admobAppId}}"/>
        <activity android:name=".MainActivity" android:exported="true" android:screenOrientation="portrait"
            android:configChanges="orientation|screenSize|keyboardHidden|uiMode" android:windowSoftInputMode="adjustResize"
            android:theme="@style/AppTheme">
            <intent-filter>
                <action android:name="android.intent.action.MAIN"/>
                <category android:name="android.intent.category.LAUNCHER"/>
            </intent-filter>
        </activity>
{cfg.get('manifest_extra', '')}
    </application>
</manifest>
""")

    for folder, lang in (('values', 'en'), ('values-ar', 'ar')):
        s = cfg['strings'][lang]
        body = '\n'.join(f'    <string name="{k}">{xml_esc(v)}</string>' for k, v in s.items())
        w(os.path.join(app, f'src/main/res/{folder}/strings.xml'),
          f'<?xml version="1.0" encoding="utf-8"?>\n<resources>\n{body}\n</resources>\n')

    for folder, parent, bg, light in (('values', 'Theme.Material.Light.NoActionBar', cfg['bg_light'], 'true'),
                                      ('values-night', 'Theme.Material.NoActionBar', cfg['bg_dark'], 'false')):
        w(os.path.join(app, f'src/main/res/{folder}/themes.xml'), f"""<?xml version="1.0" encoding="utf-8"?>
<resources>
    <style name="AppTheme" parent="android:{parent}">
        <item name="android:windowBackground">@color/app_bg</item>
        <item name="android:statusBarColor">@color/app_bg</item>
        <item name="android:windowLightStatusBar">{light}</item>
        <item name="android:colorAccent">@color/app_accent</item>
    </style>
    <color name="app_bg">{bg}</color>
    <color name="app_accent">{cfg.get('accent', '#0E9F6E')}</color>
</resources>
""")

    jdir = os.path.join(app, 'src/main/java', *pkg.split('.'))
    os.makedirs(jdir, exist_ok=True)
    custom = os.path.join(ROOT, 'apps', short, 'java')
    for f in os.listdir(os.path.join(TPL, 'java')):
        src = os.path.join(custom, f) if os.path.exists(os.path.join(custom, f)) else os.path.join(TPL, 'java', f)
        t = open(src, encoding='utf-8').read().replace('__PKG__', pkg)
        t = t.replace('__BG_LIGHT__', cfg['bg_light']).replace('__BG_DARK__', cfg['bg_dark'])
        w(os.path.join(jdir, f), t)
    if os.path.isdir(custom):
        for f in os.listdir(custom):
            if not os.path.exists(os.path.join(TPL, 'java', f)):
                w(os.path.join(jdir, f), open(os.path.join(custom, f), encoding='utf-8').read().replace('__PKG__', pkg))

    extra_res = os.path.join(ROOT, 'apps', short, 'res')
    if os.path.isdir(extra_res):
        shutil.copytree(extra_res, os.path.join(app, 'src/main/res'), dirs_exist_ok=True)
    os.makedirs(os.path.join(app, 'src/main/assets'), exist_ok=True)
    shutil.copy(os.path.join(TPL, 'web', 'common.js'), os.path.join(app, 'src/main/assets', 'common.js'))
    render_icons(short, app)
    print('generated', out)


def render_icons(short, app):
    from playwright.sync_api import sync_playwright
    svg = open(os.path.join(ROOT, 'apps', short, 'icon.svg'), encoding='utf-8').read()
    fg = re.sub(r'<g id="bg".*?</g>', '', svg, flags=re.S)
    bgonly = re.sub(r'<g id="fg".*?</g>', '', svg, flags=re.S)
    dens = {'mdpi': 1, 'hdpi': 1.5, 'xhdpi': 2, 'xxhdpi': 3, 'xxxhdpi': 4}
    res = os.path.join(app, 'src/main/res')
    store = os.path.join(ROOT, 'apps', short, 'store')
    os.makedirs(store, exist_ok=True)
    with sync_playwright() as p:
        b = p.chromium.launch()
        pg = b.new_page()

        def shot(markup, size, path, round_=False):
            r = 'border-radius:22%;overflow:hidden;' if round_ else ''
            pg.set_viewport_size({'width': size, 'height': size})
            pg.set_content(f'<html><body style="margin:0;background:transparent"><div style="width:{size}px;height:{size}px;{r}">'
                           + markup.replace('<svg ', f'<svg width="{size}" height="{size}" ', 1) + '</div></body></html>')
            os.makedirs(os.path.dirname(path), exist_ok=True)
            pg.screenshot(path=path, omit_background=True)

        for d, k in dens.items():
            shot(svg, int(48 * k), os.path.join(res, f'mipmap-{d}', 'ic_launcher.png'), round_=True)
            shot(fg, int(108 * k), os.path.join(res, f'mipmap-{d}', 'ic_launcher_foreground.png'))
            shot(bgonly, int(108 * k), os.path.join(res, f'mipmap-{d}', 'ic_launcher_background.png'))
        shot(svg, 512, os.path.join(store, 'icon-512.png'))
        b.close()
    w(os.path.join(res, 'mipmap-anydpi-v26', 'ic_launcher.xml'),
      '<?xml version="1.0" encoding="utf-8"?>\n<adaptive-icon xmlns:android="http://schemas.android.com/apk/res/android">\n'
      '    <background android:drawable="@mipmap/ic_launcher_background"/>\n'
      '    <foreground android:drawable="@mipmap/ic_launcher_foreground"/>\n'
      '    <monochrome android:drawable="@mipmap/ic_launcher_foreground"/>\n</adaptive-icon>\n')


if __name__ == '__main__':
    for s in sys.argv[1:]:
        gen(s)
