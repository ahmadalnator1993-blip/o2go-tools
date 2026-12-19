import UIKit
import WebKit
import AVFoundation
import Photos

/// Hosts the shared TrustTalk UI (Web/index.html, the same page as Android) in a WKWebView.
/// A small JS shim exposes `window.Android` so the page runs unchanged; native calls arrive here.
final class WebViewController: UIViewController, WKScriptMessageHandler, WKUIDelegate, WKNavigationDelegate {
    private var web: WKWebView!
    private var cam: CamEngine!
    private var rv: Reviewer!
    private var store: Store!
    private var ads: Ads!

    override var prefersStatusBarHidden: Bool { true }
    override var supportedInterfaceOrientations: UIInterfaceOrientationMask { .portrait }

    private var camIsOpen = false

    override func viewDidLoad() {
        super.viewDidLoad()
        view.backgroundColor = .black
        cam = CamEngine(js: makeJS())
        store = Store()
        ads = Ads(host: self)
        ads.busy = { [weak self] in self?.cam.recording ?? false }
        ads.inCamera = { [weak self] in self?.camIsOpen ?? false }
        ads.onVisible = { [weak self] v in self?.web?.evaluateJavaScript("window.onBanner&&window.onBanner(\(v))", completionHandler: nil) }
        store.onChange = { [weak self] in self?.pushState() }
        cam.preview.frame = view.bounds
        cam.preview.autoresizingMask = [.flexibleWidth, .flexibleHeight]
        view.addSubview(cam.preview)
        rv = Reviewer(js: makeJS(), cam: cam)
        rv.view.frame = view.bounds
        rv.view.autoresizingMask = [.flexibleWidth, .flexibleHeight]
        view.addSubview(rv.view)
        let cfg = WKWebViewConfiguration()
        cfg.allowsInlineMediaPlayback = true
        cfg.mediaTypesRequiringUserActionForPlayback = []
        let uc = WKUserContentController()
        uc.add(self, name: "tt")
        uc.addUserScript(WKUserScript(source: Self.shim(), injectionTime: .atDocumentStart, forMainFrameOnly: true))
        cfg.userContentController = uc
        web = WKWebView(frame: view.bounds, configuration: cfg)
        web.autoresizingMask = [.flexibleWidth, .flexibleHeight]
        web.isOpaque = false
        web.backgroundColor = .black
        web.scrollView.isScrollEnabled = false
        web.scrollView.contentInsetAdjustmentBehavior = .never
        web.uiDelegate = self
        web.navigationDelegate = self
        view.addSubview(web)
        // copy the bundled UI to Documents so the page can also read the recordings in Documents/rec
        let docs = FileManager.default.urls(for: .documentDirectory, in: .userDomainMask)[0]
        let dst = CamEngine.webDir()
        Self.installWeb(to: dst)
        CamEngine.ensureRecDir()
        web.loadFileURL(dst.appendingPathComponent("index.html"), allowingReadAccessTo: docs)
    }

    /// JS bridge: synchronous getters return values baked in at load time; actions post messages.
    private func pushState() {
        ads.disabled = store.adFree || store.pro
        let j = store.stateJSON()
        web?.evaluateJavaScript("window.__ttState=\(j);window.onStore&&window.onStore(\(j))", completionHandler: nil)
    }

    override func viewDidLayoutSubviews() { super.viewDidLayoutSubviews(); rv?.layout() }

    override func viewDidAppear(_ animated: Bool) {
        super.viewDidAppear(animated)
        // start ads a little later so the SDK start-up never competes with the first taps
        DispatchQueue.main.asyncAfter(deadline: .now() + 3) { [weak self] in
            guard let s = self, !s.store.pro else { return }   // No Ads users still get the rewarded unlocks
            s.ads.start()
        }
    }

    static func installWeb(to dst: URL) {
        guard let src = Bundle.main.url(forResource: "Web", withExtension: nil) else { return }
        let fm = FileManager.default
        do { if fm.fileExists(atPath: dst.path) { try fm.removeItem(at: dst) } } catch { }
        do { try fm.copyItem(at: src, to: dst) } catch { }
    }

    private func makeJS() -> (String) -> Void {
        return { [weak self] code in
            DispatchQueue.main.async {
                guard let s = self, let w = s.web else { return }
                w.evaluateJavaScript(code, completionHandler: nil)
            }
        }
    }

    static func shim() -> String {
        let caps = CamEngine.caps().replacingOccurrences(of: "'", with: "")
        return """
        (function(){
          const post = (m, a) => { try{ webkit.messageHandlers.tt.postMessage({ m:m, a:a || [] }); }catch(e){} };
          window.TT_IOS = true;
          // instant taps (no double-tap-zoom wait) everywhere
          document.addEventListener('DOMContentLoaded', () => { const st = document.createElement('style'); st.textContent = '*{touch-action:manipulation;-webkit-tap-highlight-color:transparent}'; document.head.appendChild(st); });
          // coalesce camera param updates to one per animation frame (slider drags fire many events)
          let __pj = null, __pq = false;
          const __flushParams = () => { __pq = false; if (__pj !== null) { post('camParams', [__pj]); __pj = null; } };
          document.addEventListener('DOMContentLoaded', () => { try {
            const by = document.getElementById('buyMonth'); if (!by) return;
            const ar=(navigator.language||'en').indexOf('ar')===0;const mk=(t,u)=>{const a=document.createElement('a');a.textContent=t;a.href='#';a.style.cssText='color:inherit;text-decoration:underline;margin:0 6px';a.onclick=e=>{e.preventDefault();post('openUrl',[u]);};return a;};const row=document.createElement('p');row.style.cssText='text-align:center;font-size:11px;opacity:.8;margin:6px 0';row.appendChild(mk(ar?'سياسة الخصوصية':'Privacy Policy','https://ahmadalnator1993-blip.github.io/o2go-tools/trusttalk/privacy.html'));row.appendChild(mk(ar?'شروط الاستخدام':'Terms of Use (EULA)','https://www.apple.com/legal/internet-services/itunes/dev/stdeula/'));
            const rn = by.parentNode.querySelector('.renew'); (rn || by).insertAdjacentElement('afterend', row);
            const rv = document.getElementById('rvRow'); if (rv) rv.remove();
          } catch (e) {} });
          window.Android = {
            camAvailable: () => true,
            hasMakeup: () => true,
            edAvailable: () => true,
            adBreak: () => post('adBreak'),
            edOpen: j => post('edOpen', [j]),
            edClose: () => post('edClose'),
            edParams: j => post('edParams', [j]),
            edFx: (f, w) => post('edFx', [f, w]),
            edPlay: on => post('edPlay', [!!on]),
            edSeek: ms => post('edSeek', [ms]),
            edPanel: f => post('edPanel', [f]),
            edExport: j => post('edExport', [j]),
            camCaps: () => '\(caps)',
            camOpen: j => post('camOpen', [j]),
            camClose: () => post('camClose'),
            camParams: j => { __pj = j; if (!__pq) { __pq = true; requestAnimationFrame(__flushParams); } },
            camAudio: (fx, wet, gn) => post('camAudio', [fx, wet, gn]),
            camRecord: on => post('camRecord', [!!on]),
            camPause: on => post('camPause', [!!on]),
            camSnap: () => post('camSnap'),
            camSfx: b64 => post('camSfx', [b64]),
            camReFx: (n, fx, wet, idx) => post('camReFx', [n, fx, wet, idx]),
            camSave: (n, name, share) => { post('camSave', [n, name, !!share]); return 'ok'; },
            state: () => { post('state'); return JSON.stringify(window.__ttState || { app:true, pro:false, adFree:false }); },
            buy: sku => post('buy', [sku]),
            restore: () => post('restore'),
            manageSubs: () => post('manageSubs'),
            privacyOptions: () => post('privacyOptions'),
            banner: on => post('banner', [!!on]),
            openCaptions: n => post('openCaptions', [n || '']),
            reward: k => post('reward', [k || '']),
            begin: (mime, name) => { post('begin', [mime, name]); return 'ok'; },
            chunk: b64 => post('chunk', [b64]),
            finish: share => { post('finish', [!!share]); return 'ok'; }
          };
        })();
        """
    }

    func userContentController(_ uc: WKUserContentController, didReceive message: WKScriptMessage) {
        guard let body = message.body as? [String: Any], let m = body["m"] as? String else { return }
        let a = body["a"] as? [Any] ?? []
        switch m {
        case "adBreak": ads.adBreak()
        case "edOpen":
            if let j = a.first as? String {
                cam.close(); camIsOpen = false
                web.isOpaque = false; web.backgroundColor = .clear; web.scrollView.backgroundColor = .clear
                rv.open(j)
            }
        case "edClose":
            rv.close()
            if !camIsOpen { web.isOpaque = true; web.backgroundColor = .black }
        case "edParams": if let j = a.first as? String { rv.params(j) }
        case "edFx": if a.count >= 2 { rv.setFx(a[0] as? String ?? "studio", (a[1] as? NSNumber)?.intValue ?? 30) }
        case "edPlay": rv.play((a.first as? Bool) ?? false)
        case "edSeek": rv.seek((a.first as? NSNumber)?.doubleValue ?? 0)
        case "edPanel": rv.setPanel(CGFloat((a.first as? NSNumber)?.doubleValue ?? 0))
        case "edExport": if let j = a.first as? String { rv.export(j) }
        case "camOpen":
            rv.close()
            if let j = a.first as? String, let d = j.data(using: .utf8), let o = try? JSONSerialization.jsonObject(with: d) as? [String: Any] {
                web.isOpaque = false; web.backgroundColor = .clear; web.scrollView.backgroundColor = .clear
                cam.open(o); camIsOpen = true
            }
        case "openUrl": if let u = URL(string: a.first as? String ?? "") { UIApplication.shared.open(u) }
        case "camClose": camIsOpen = false; cam.close(); if !rv.isOpen { web.isOpaque = true; web.backgroundColor = .black }
        case "camParams": if let j = a.first as? String { cam.params(j) }
        case "camAudio": if a.count >= 2 { cam.fx = a[0] as? String ?? "studio"; cam.wet = (a[1] as? NSNumber)?.intValue ?? 30 }
        case "camRecord": if (a.first as? Bool) == true { cam.start() } else { cam.stop() }
        case "camPause": cam.pause((a.first as? Bool) ?? false)
        case "camSnap": cam.snap()
        case "camSfx":
            if let b = a.first as? String, let d = Data(base64Encoded: b) {
                cam.addSfx(CamEngine.pcm16(d))
            }
        case "camReFx": if a.count >= 4 { cam.reFxByName(a[0] as? String ?? "", fx: a[1] as? String ?? "none", wet: (a[2] as? NSNumber)?.intValue ?? 30, idx: (a[3] as? NSNumber)?.intValue ?? 1) }
        case "camSave":
            if a.count >= 3 {
                let r = cam.save(name: a[0] as? String ?? "", share: (a[2] as? Bool) ?? false, from: self) { [weak self] in self?.ads.afterSave() }
                if r == "ok" { store.useFreeVideo() }
            }
        case "begin": Saver.shared.begin(name: a.count > 1 ? (a[1] as? String ?? "TrustTalk.mp4") : "TrustTalk.mp4")
        case "chunk": if let s = a.first as? String { Saver.shared.chunk(s) }
        case "finish":
            Saver.shared.finish(share: a.first as? Bool ?? false, from: self)
            store.useFreeVideo(); ads.afterSave()
        case "state": pushState()
        case "buy":
            let sku = a.first as? String ?? ""
            Task { @MainActor in _ = await self.store.buy(sku); self.pushState() }
        case "restore": Task { @MainActor in await self.store.restore(); self.pushState() }
        case "manageSubs": Task { @MainActor in await self.store.manage(); await self.store.refresh() }
        case "privacyOptions": ads.privacyOptions()
        case "banner": ads.show((a.first as? Bool) ?? false)
        case "reward":
            let k = (a.first as? String ?? "").replacingOccurrences(of: "'", with: "")
            ads.showRewarded { [weak self] ok in
                self?.web?.evaluateJavaScript("window.onReward&&window.onReward('\(k)',\(ok))", completionHandler: nil)
            }
        case "openCaptions":
            // keep the take in Photos first so it is there to pick inside TrustTalk Captions
            if let n = a.first as? String, !n.isEmpty { _ = cam.save(name: n, share: false, from: self) }
            let store = URL(string: "https://apps.apple.com/app/id6847106273")!
            if let app = URL(string: "ttcaptions://open") {
                UIApplication.shared.open(app, options: [:]) { ok in if !ok { UIApplication.shared.open(store) } }
            } else { UIApplication.shared.open(store) }
        default: break
        }
    }

    // camera + mic permission for getUserMedia inside the page
    @available(iOS 15.0, *)
    func webView(_ webView: WKWebView, requestMediaCapturePermissionFor origin: WKSecurityOrigin, initiatedByFrame frame: WKFrameInfo,
                 type: WKMediaCaptureType, decisionHandler: @escaping (WKPermissionDecision) -> Void) {
        decisionHandler(.grant)
    }
}

/// Collects the recorded video sent from the page in base64 chunks and saves it to Photos / shares it.
final class Saver {
    static let shared = Saver()
    private var url: URL?
    private var handle: FileHandle?

    func begin(name: String) {
        let u = FileManager.default.temporaryDirectory.appendingPathComponent(name)
        try? FileManager.default.removeItem(at: u)
        FileManager.default.createFile(atPath: u.path, contents: nil)
        handle = try? FileHandle(forWritingTo: u); url = u
    }
    func chunk(_ b64: String) { if let d = Data(base64Encoded: b64) { handle?.write(d) } }
    func finish(share: Bool, from vc: UIViewController) {
        try? handle?.close(); handle = nil
        guard let u = url else { return }
        if share {
            DispatchQueue.main.async { vc.present(UIActivityViewController(activityItems: [u], applicationActivities: nil), animated: true) }
        } else {
            PHPhotoLibrary.requestAuthorization(for: .addOnly) { st in
                guard st == .authorized || st == .limited else { return }
                PHPhotoLibrary.shared().performChanges({ PHAssetChangeRequest.creationRequestForAssetFromVideo(atFileURL: u) }, completionHandler: nil)
            }
        }
    }
}
