# Drives the TrustTalk page on the emulator through Chrome DevTools: record a take, use the live review, export.
import json, subprocess, sys, time, urllib.request
import websocket

out, pkg = sys.argv[1], sys.argv[2]
log = open(f'{out}/steps.txt', 'w')
def L(*a):
    t = ' '.join(str(x) for x in a); print(t); log.write(t + '\n'); log.flush()
def sh(c): return subprocess.run(c, shell=True, capture_output=True, text=True).stdout
def shot(n): sh(f'adb shell screencap -p /sdcard/s.png && adb pull /sdcard/s.png {out}/{n}.png')

pages = []
for _ in range(20):
    try:
        pages = [p for p in json.load(urllib.request.urlopen('http://127.0.0.1:9222/json')) if p.get('type') == 'page' and 'appassets' in p.get('url', '')]
        if pages: break
    except Exception: pass
    time.sleep(2)
if not pages: L('NO DEVTOOLS PAGE'); sys.exit(1)
ws = websocket.create_connection(pages[0]['webSocketDebuggerUrl'], timeout=60, suppress_origin=True)
mid = 0
def ev(js):
    global mid; mid += 1
    ws.send(json.dumps({'id': mid, 'method': 'Runtime.evaluate', 'params': {'expression': js, 'returnByValue': True, 'awaitPromise': True}}))
    while True:
        r = json.loads(ws.recv())
        if r.get('id') == mid:
            res = r.get('result', {})
            if 'exceptionDetails' in res: return 'EXC: ' + json.dumps(res['exceptionDetails'])[:300]
            return res.get('result', {}).get('value')
def wait(js, secs, step=0.5):
    end = time.time() + secs
    while time.time() < end:
        v = ev(js)
        if v: return v
        time.sleep(step)
    return None
ev("window.__errs=[];addEventListener('error',e=>__errs.push(String(e.message)));")
ev("const g=id=>document.getElementById(id);window.__g=g;")
L('lang', ev("document.documentElement.lang||'ar'"))
# script, no countdown, 1080
ev("""(()=>{const t=__g('script');t.value='مساء الخير يا جماعة\\nهاد فيديو تجربة للمراجعة\\nسطر ثالث للتجربة\\nوسطر رابع';t.dispatchEvent(new Event('input'));
 const c=document.querySelector('#cdSeg button[data-v="0"]'); c&&c.click(); const q=document.querySelector('#qSeg button[data-v="1080"]'); q&&q.click(); return 1})()""")
ev("__g('start').click()")
ok = wait("!__g('cam').classList.contains('hide') && document.documentElement.classList.contains('native')", 25)
L('camera open (native):', ok); time.sleep(5); shot('01-camera')
L('fps chip:', ev("__g('fpsChip').textContent"))
# tap the script -> size bar, then bigger
ev("""(()=>{const p=__g('prompt'),r=p.getBoundingClientRect(),o={bubbles:true,pointerId:1,clientX:r.left+r.width/2,clientY:r.top+40};
 p.dispatchEvent(new PointerEvent('pointerdown',o));p.dispatchEvent(new PointerEvent('pointerup',o));return 1})()""")
time.sleep(0.6); L('size bar shown:', ev("!__g('fsBar').classList.contains('hide')"), 'size', ev("__g('fsLive').textContent"))
ev("__g('fsPlus').click();__g('fsPlus').click();__g('fsPlus').click()"); time.sleep(0.4)
L('size after +3:', ev("__g('fsLive').textContent"), 'p fontSize', ev("(document.querySelector('#scroller p')||{}).style.fontSize"))
shot('02-text-size')
# pick the black & white look on the camera
ev("__g('bWand').click()"); time.sleep(1)
ev("(document.querySelector('#fstrip .f[data-l=\"noir\"]')||{click(){}}).click()"); time.sleep(2); shot('03-camera-noir')
# record ~6 s
ev("__g('rec').click()")
L('recording:', wait("!__g('timer').classList.contains('hide')", 10)); time.sleep(6); shot('04-recording')
L('fps chip while recording:', ev("__g('fpsChip').textContent"))
ev("__g('rec').click()")
ok = wait("!__g('done').classList.contains('hide')", 30)
L('review shown:', ok, 'ed mode:', ev("document.documentElement.classList.contains('ed')"))
time.sleep(4)
L('duration label:', ev("__g('edD').textContent"), 'fmt:', ev("__g('fmt').textContent"))
shot('05-review-noir')
# play
ev("__g('edPP').click()"); time.sleep(2.5)
L('playing:', ev("__g('edPP').textContent"), 'time:', ev("__g('edT').textContent")); shot('06-playing')
ev("__g('edPP').click()"); time.sleep(0.8)
# seek to the middle
ev("(()=>{const s=__g('edPos');s.value=500;s.dispatchEvent(new Event('input'));s.dispatchEvent(new Event('change'));return 1})()"); time.sleep(1.5)
L('after seek to 50%:', ev("__g('edT').textContent"), 'slider', ev("__g('edPos').value")); shot('07-seek-middle')
# change the look live
ev("(document.querySelector('#edStrip button[data-l=\"vivid\"]')||{click(){}}).click()"); time.sleep(1.5); shot('08-look-vivid')
ev("(()=>{const s=__g('edAdj');s.value=s.max;s.dispatchEvent(new Event('input'));return s.value})()"); time.sleep(1); shot('09-vivid-full')
# voice: echo at 80% while playing
ev("document.querySelector('#edTabs button[data-t=\"voice\"]').click()"); time.sleep(0.5)
ev("(document.querySelector('#edFx button[data-v=\"echo\"]')||{click(){}}).click()")
ev("(()=>{const s=__g('edWet');s.value=80;s.dispatchEvent(new Event('input'));return 1})()")
ev("__g('edPP').click()"); time.sleep(2); shot('10-voice-echo-playing')
L('voice on:', ev("(document.querySelector('#edFx .on')||{}).dataset?.v"), 'upsell open:', ev("!__g('upsell').classList.contains('hide')"))
ev("__g('edPP').click()"); time.sleep(0.5)
# save -> export
t0 = time.time(); ev("__g('download').click()")
prog = []
end = time.time() + 240
while time.time() < end:
    f = ev("__g('fmt').textContent") or ''
    if not prog or prog[-1] != f: prog.append(f)
    if 'انحفظ' in f or 'Saved' in f or 'خطأ' in f or 'ما زبط' in f: break
    time.sleep(1)
L('export took %.1fs' % (time.time() - t0)); L('export messages:', prog[:3], '...', prog[-3:])
shot('11-saved')
L('files:', sh(f'adb shell run-as {pkg} ls -la files/rec'))
# back to the camera from the review
ev("__g('again').click()")
L('camera again:', wait("!__g('cam').classList.contains('hide')", 20)); time.sleep(5); shot('12-camera-again')
L('page errors:', ev("JSON.stringify(window.__errs)"))
ws.close()
