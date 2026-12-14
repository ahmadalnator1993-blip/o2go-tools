import UIKit
import WebKit
import AVFoundation
import Photos
import PhotosUI
import UniformTypeIdentifiers

/// Hosts the shared Captions UI (the same index.html as Android) in a WKWebView served from app://local/assets/.
/// A JS shim defines `window.Android` so the page runs unchanged; native calls arrive in userContentController.
final class MainViewController: UIViewController, WKScriptMessageHandler, WKNavigationDelegate, WKUIDelegate,
                                PHPickerViewControllerDelegate, UIImagePickerControllerDelegate, UINavigationControllerDelegate {
    private var web: WKWebView!
    private var store: Store!
    private var ads: Ads!
    private var webBottom: NSLayoutConstraint!
    private let schemes = SchemeHandler()
    private var input: URL?
    private var exporting = false
    private var frames: [(Double, Data)] = []

    override var prefersStatusBarHidden: Bool { false }
    override var preferredStatusBarStyle: UIStatusBarStyle { .lightContent }
    override var supportedInterfaceOrientations: UIInterfaceOrientationMask { .portrait }

    override func viewDidLoad() {
        super.viewDidLoad()
        view.backgroundColor = .black
        SchemeHandler.ensureMediaDir()
        store = Store()
        store.onChange = makeStoreCallback()
        ads = Ads(host: self)
        ads.disabled = store.adFree
        ads.onHeight = { [weak self] h in
            guard let s = self, let c = s.webBottom, c.constant != -h else { return }
            c.constant = -h
            UIView.animate(withDuration: 0.2) { s.view.layoutIfNeeded() }
        }
        web = WKWebView(frame: .zero, configuration: makeConfig())
        layoutWeb()
        loadPage()
    }

    private func makeStoreCallback() -> () -> Void {
        return { [weak self] in self?.pushStore() }
    }

    private func makeConfig() -> WKWebViewConfiguration {
        let cfg = WKWebViewConfiguration()
        cfg.allowsInlineMediaPlayback = true
        cfg.mediaTypesRequiringUserActionForPlayback = []
        cfg.setURLSchemeHandler(schemes, forURLScheme: SchemeHandler.scheme)
        let uc = WKUserContentController()
        uc.add(self, name: "tt")
        uc.addUserScript(WKUserScript(source: Self.shim(), injectionTime: .atDocumentStart, forMainFrameOnly: true))
        uc.addUserScript(WKUserScript(source: Self.exportJS, injectionTime: .atDocumentEnd, forMainFrameOnly: true))
        cfg.userContentController = uc
        return cfg
    }

    private func layoutWeb() {
        web.translatesAutoresizingMaskIntoConstraints = false
        web.isOpaque = false
        web.backgroundColor = UIColor(red: 0.05, green: 0.06, blue: 0.08, alpha: 1)
        web.scrollView.backgroundColor = web.backgroundColor
        web.scrollView.contentInsetAdjustmentBehavior = .never
        web.navigationDelegate = self
        web.uiDelegate = self
        view.addSubview(web)
        NSLayoutConstraint.activate([
            web.leadingAnchor.constraint(equalTo: view.leadingAnchor),
            web.trailingAnchor.constraint(equalTo: view.trailingAnchor),
            web.topAnchor.constraint(equalTo: view.safeAreaLayoutGuide.topAnchor),
        ])
        webBottom = web.bottomAnchor.constraint(equalTo: view.safeAreaLayoutGuide.bottomAnchor)
        webBottom.isActive = true
    }

    override func viewDidAppear(_ animated: Bool) {
        super.viewDidAppear(animated)
        // a little later, so the SDK start-up never competes with the first taps
        DispatchQueue.main.asyncAfter(deadline: .now() + 3) { [weak self] in
            guard let s = self, !s.store.pro else { return }
            s.ads.start()
        }
    }

    private func loadPage() {
        if let u = URL(string: SchemeHandler.base + "/assets/index.html") { web.load(URLRequest(url: u)) }
    }

    func webView(_ webView: WKWebView, didFinish navigation: WKNavigation!) { pushStore() }

    // alert()/prompt() used by the page
    func webView(_ webView: WKWebView, runJavaScriptAlertPanelWithMessage message: String, initiatedByFrame frame: WKFrameInfo, completionHandler: @escaping () -> Void) {
        let a = UIAlertController(title: nil, message: message, preferredStyle: .alert)
        a.addAction(UIAlertAction(title: "OK", style: .default) { _ in completionHandler() })
        present(a, animated: true)
    }

    func webView(_ webView: WKWebView, runJavaScriptTextInputPanelWithPrompt prompt: String, defaultText: String?, initiatedByFrame frame: WKFrameInfo, completionHandler: @escaping (String?) -> Void) {
        let a = UIAlertController(title: nil, message: prompt, preferredStyle: .alert)
        a.addTextField { $0.text = defaultText }
        a.addAction(UIAlertAction(title: "Cancel", style: .cancel) { _ in completionHandler(nil) })
        a.addAction(UIAlertAction(title: "OK", style: .default) { _ in completionHandler(a.textFields?.first?.text) })
        present(a, animated: true)
    }

    func webView(_ webView: WKWebView, runJavaScriptConfirmPanelWithMessage message: String, initiatedByFrame frame: WKFrameInfo, completionHandler: @escaping (Bool) -> Void) {
        let a = UIAlertController(title: nil, message: message, preferredStyle: .alert)
        a.addAction(UIAlertAction(title: "Cancel", style: .cancel) { _ in completionHandler(false) })
        a.addAction(UIAlertAction(title: "OK", style: .default) { _ in completionHandler(true) })
        present(a, animated: true)
    }

    /* ------------------------------------------------------------------ JS bridge */
    static func shim() -> String {
        let lang = Locale.preferredLanguages.first.map { String($0.prefix(2)) } ?? "en"
        let ready = Whisper.modelReady() ? "true" : "false"
        let pro = (UserDefaults.standard.bool(forKey: "tt_pro") || UserDefaults.standard.bool(forKey: "tt_rc")) ? "true" : "false"
        return """
        (function(){
          const post = (m, a) => window.webkit.messageHandlers.tt.postMessage({ m: m, a: a || [] });
          window.__ttPro = \(pro); window.__ttModel = \(ready);
          document.addEventListener('DOMContentLoaded', () => { try {
            const pay = document.getElementById('pay'); if (!pay) return;
            pay.querySelectorAll('a').forEach(x => { if ((x.getAttribute('onclick') || '').indexOf('rcBox') >= 0) { const pv = x.previousSibling; if (pv && pv.nodeType === 3) pv.textContent = pv.textContent.replace('·', ''); x.remove(); } });
            const rb = document.getElementById('rcBox'); if (rb) rb.remove();
            const ar=(navigator.language||'en').indexOf('ar')===0;const mk=(t,u)=>{const a=document.createElement('a');a.textContent=t;a.href='#';a.style.cssText='color:inherit;text-decoration:underline;margin:0 6px';a.onclick=e=>{e.preventDefault();post('openUrl',[u]);};return a;};const row=document.createElement('p');row.style.cssText='text-align:center;font-size:11px;opacity:.8;margin:6px 0';row.appendChild(mk(ar?'سياسة الخصوصية':'Privacy Policy','https://ahmadalnator1993-blip.github.io/o2go-tools/captions/privacy.html'));row.appendChild(mk(ar?'شروط الاستخدام':'Terms of Use (EULA)','https://www.apple.com/legal/internet-services/itunes/dev/stdeula/'));
            const ps = pay.querySelectorAll('p.small'), last = ps[ps.length - 1];
            if (last) { last.removeAttribute('data-t'); last.textContent = ar ? 'الاشتراك بيتجدد تلقائياً، وبتقدر تلغيه بأي وقت من إعدادات حساب Apple.' : 'Subscription renews automatically. Cancel anytime in your Apple Account settings.'; last.parentNode.appendChild(row); }
          } catch (e) {} });
          window.Android = {
            ios: true,
            lang: () => '\(lang)',
            isPro: () => !!window.__ttPro,
            serverReady: () => true,
            modelReady: () => !!window.__ttModel,
            pickVideo: () => post('pickVideo'),
            recordVideo: () => post('recordVideo'),
            transcribe: l => post('transcribe', [l || '']),
            translate: j => post('translate', [j]),
            exportVideo: (spec, share) => { window.__ttExport && window.__ttExport(spec, !!share); },
            buy: sku => post('buy', [sku]),
            restore: () => post('restore'),
            manage: () => post('manage'),
            reward: k => post('reward', [k || '']),
            redeem: c => new Promise(res => { window.__ttRedeemCb = res; post('redeem', [c || '']); }),
            _post: post
          };
        })();
        """
    }

    func userContentController(_ uc: WKUserContentController, didReceive message: WKScriptMessage) {
        guard let body = message.body as? [String: Any], let m = body["m"] as? String else { return }
        let a = body["a"] as? [Any] ?? []
        switch m {
        case "pickVideo": pickVideo()
        case "openUrl": if let u = URL(string: a.first as? String ?? "") { UIApplication.shared.open(u) }
        case "recordVideo": recordVideo()
        case "transcribe": transcribe(a.first as? String ?? "")
        case "translate": translate(a.first as? String ?? "{}")
        case "exportBegin": frames = []
        case "exportFrame": addFrame(a)
        case "exportGo": exportGo(a)
        case "exportFail": exporting = false
        case "buy": buy(a.first as? String ?? "captions_monthly")
        case "restore": restore()
        case "manage": manage()
        case "reward":
            let k = (a.first as? String ?? "").replacingOccurrences(of: "'", with: "")
            ads.showRewarded { [weak self] ok in self?.js("window.onReward&&onReward('\(k)',\(ok))") }
        case "redeem": redeem(a.first as? String ?? "")
        default: break
        }
    }

    func js(_ code: String) {
        DispatchQueue.main.async { [weak self] in self?.web?.evaluateJavaScript(code, completionHandler: nil) }
    }

    static func q(_ s: String) -> String {
        guard let d = try? JSONSerialization.data(withJSONObject: [s]), let j = String(data: d, encoding: .utf8) else { return "\"\"" }
        return String(j.dropFirst().dropLast())
    }

    /* ------------------------------------------------------------------ store */
    private func pushStore() {
        ads?.disabled = store.adFree
        let j = store.stateJSON()
        js("window.__ttPro=\(store.pro ? "true" : "false");window.onStore&&onStore(\(j))")
    }

    private func buy(_ sku: String) { Task { @MainActor in await self.store.buy(sku); self.pushStore() } }
    private func redeem(_ code: String) {
        let ok = store.redeem(code)
        if ok { pushStore() }
        js("window.__ttRedeemCb&&__ttRedeemCb(\(ok ? "true" : "false"))")
    }
    private func restore() { Task { @MainActor in await self.store.restore(); self.pushStore() } }
    private func manage() {
        let scene = view.window?.windowScene
        Task { @MainActor in await self.store.manage(from: scene) }
    }

    /* ------------------------------------------------------------------ pick / record */
    private func pickVideo() {
        var c = PHPickerConfiguration()
        c.filter = .videos
        c.selectionLimit = 1
        c.preferredAssetRepresentationMode = .current
        let p = PHPickerViewController(configuration: c)
        p.delegate = self
        present(p, animated: true)
    }

    func picker(_ picker: PHPickerViewController, didFinishPicking results: [PHPickerResult]) {
        picker.dismiss(animated: true)
        guard let item = results.first?.itemProvider, item.hasItemConformingToTypeIdentifier(UTType.movie.identifier) else {
            js("window.onVideo && onVideo({ok:false,err:'cancel'})"); return
        }
        js("window.onBusy && onBusy(true)")
        item.loadFileRepresentation(forTypeIdentifier: UTType.movie.identifier) { [weak self] url, error in
            guard let self = self else { return }
            guard let u = url else { self.js("window.onVideo && onVideo({ok:false,err:\(Self.q(error?.localizedDescription ?? "nodata"))})"); return }
            self.importVideo(u, move: false)
        }
    }

    private func recordVideo() {
        guard UIImagePickerController.isSourceTypeAvailable(.camera) else {
            js("window.onVideo && onVideo({ok:false,err:'no camera'})"); return
        }
        let p = UIImagePickerController()
        p.sourceType = .camera
        p.mediaTypes = [UTType.movie.identifier]
        p.cameraCaptureMode = .video
        p.videoQuality = .typeHigh
        p.videoMaximumDuration = 600
        if UIImagePickerController.isCameraDeviceAvailable(.front) { p.cameraDevice = .front }
        p.delegate = self
        present(p, animated: true)
    }

    func imagePickerControllerDidCancel(_ picker: UIImagePickerController) {
        picker.dismiss(animated: true)
        js("window.onVideo && onVideo({ok:false,err:'cancel'})")
    }

    func imagePickerController(_ picker: UIImagePickerController, didFinishPickingMediaWithInfo info: [UIImagePickerController.InfoKey: Any]) {
        picker.dismiss(animated: true)
        guard let u = info[.mediaURL] as? URL else { js("window.onVideo && onVideo({ok:false,err:'nodata'})"); return }
        js("window.onBusy && onBusy(true)")
        DispatchQueue.global(qos: .userInitiated).async { self.importVideo(u, move: true) }
    }

    /// Copies the video into Documents/media (served as app://local/media/...) and reports its display size.
    private func importVideo(_ src: URL, move: Bool) {
        cleanMedia()
        let ext = src.pathExtension.isEmpty ? "mov" : src.pathExtension.lowercased()
        let dst = SchemeHandler.mediaDir.appendingPathComponent("in_\(Int(Date().timeIntervalSince1970 * 1000)).\(ext)")
        do {
            if move { try FileManager.default.moveItem(at: src, to: dst) } else { try FileManager.default.copyItem(at: src, to: dst) }
        } catch {
            js("window.onVideo && onVideo({ok:false,err:\(Self.q(error.localizedDescription))})"); return
        }
        input = dst
        let asset = AVURLAsset(url: dst)
        var w = 1080.0, h = 1920.0
        if let t = asset.tracks(withMediaType: .video).first {
            let r = CGRect(origin: .zero, size: t.naturalSize).applying(t.preferredTransform)
            w = abs(r.width); h = abs(r.height)
        }
        let dur = CMTimeGetSeconds(asset.duration)
        let url = SchemeHandler.base + "/media/" + dst.lastPathComponent
        js("window.onVideo && onVideo({ok:true,url:\(Self.q(url)),w:\(Int(w)),h:\(Int(h)),dur:\(dur.isFinite ? dur : 0)})")
    }

    private func cleanMedia() {
        let fm = FileManager.default
        guard let list = try? fm.contentsOfDirectory(at: SchemeHandler.mediaDir, includingPropertiesForKeys: nil) else { return }
        for f in list { Whisper.removeFile(f) }
    }

    /* ------------------------------------------------------------------ transcribe / translate */
    private func transcribe(_ lang: String) {
        guard let v = input else { js("window.onTranscript && onTranscript({ok:false,err:'novideo'})"); return }
        UIApplication.shared.isIdleTimerDisabled = true
        Whisper.transcribe(video: v, lang: lang, status: { [weak self] stage, pct in
            self?.js("window.onTranscript && onTranscript({progress:\(Self.q(stage)),pct:\(pct)})")
        }, done: { [weak self] r in
            guard let self = self else { return }
            DispatchQueue.main.async { UIApplication.shared.isIdleTimerDisabled = false }
            switch r {
            case .success(let json):
                let body = json.hasPrefix("{") ? String(json.dropFirst()) : "}"
                self.js("window.__ttModel=true;window.onTranscript && onTranscript({ok:true,\(body))")
            case .failure(let e):
                self.js("window.onTranscript && onTranscript({ok:false,err:\(Self.q(e.localizedDescription))})")
            }
        })
    }

    private func translate(_ json: String) {
        guard let d = json.data(using: .utf8), let o = try? JSONSerialization.jsonObject(with: d) as? [String: Any] else {
            js("window.onTranslated && onTranslated({ok:false,err:'bad request'})"); return
        }
        let from = o["from"] as? String ?? "en", to = o["to"] as? String ?? "en"
        let texts = (o["texts"] as? [Any] ?? []).map { "\($0)" }
        Translate.run(from: from, to: to, texts: texts, progress: { [weak self] p in
            self?.js("window.onTranslated && onTranslated({progress:\(Self.q(p))})")
        }, done: { [weak self] r in
            guard let self = self else { return }
            switch r {
            case .success(let out):
                let arr = (try? JSONSerialization.data(withJSONObject: out)).flatMap { String(data: $0, encoding: .utf8) } ?? "[]"
                self.js("window.onTranslated && onTranslated({ok:true,texts:\(arr)})")
            case .failure(let e):
                self.js("window.onTranslated && onTranslated({ok:false,err:\(Self.q(e.localizedDescription))})")
            }
        })
    }

    /* ------------------------------------------------------------------ export */
    private func addFrame(_ a: [Any]) {
        guard a.count >= 2, let t = (a[0] as? NSNumber)?.doubleValue, let b64 = a[1] as? String, let d = Data(base64Encoded: b64) else { return }
        frames.append((t, d))
    }

    private func exportGo(_ a: [Any]) {
        guard !exporting, let v = input, a.count >= 3 else { return }
        let W = (a[0] as? NSNumber)?.intValue ?? 1080, H = (a[1] as? NSNumber)?.intValue ?? 1920
        let share = (a[2] as? Bool) ?? false
        exporting = true
        let keys = frames
        frames = []
        let out = SchemeHandler.mediaDir.appendingPathComponent("out_\(Int(Date().timeIntervalSince1970 * 1000)).mp4")
        UIApplication.shared.isIdleTimerDisabled = true
        DispatchQueue.global(qos: .userInitiated).async { [weak self] in
            guard let self = self else { return }
            do {
                let ex = Exporter(input: v, output: out, width: W, height: H, keys: keys)
                try ex.run { p in self.js("window.onExport && onExport({progress:\(30 + p * 70 / 100)})") }
                self.saveToPhotos(out, share: share)
            } catch {
                self.finishExport("window.onExport && onExport({ok:false,err:\(Self.q(error.localizedDescription))})")
            }
        }
    }

    private func finishExport(_ code: String) {
        exporting = false
        DispatchQueue.main.async { UIApplication.shared.isIdleTimerDisabled = false }
        js(code)
    }

    private func saveToPhotos(_ file: URL, share: Bool) {
        PHPhotoLibrary.requestAuthorization(for: .readWrite) { st in
            if st == .authorized {
                self.saveInAlbum(file, share: share)
            } else {
                PHPhotoLibrary.requestAuthorization(for: .addOnly) { st2 in
                    if st2 == .authorized || st2 == .limited { self.saveLoose(file, share: share) }
                    else { self.finishExport("window.onExport && onExport({ok:false,err:'Photos access denied'})") }
                }
            }
        }
    }

    private func saveLoose(_ file: URL, share: Bool) {
        PHPhotoLibrary.shared().performChanges({
            _ = PHAssetChangeRequest.creationRequestForAssetFromVideo(atFileURL: file)
        }, completionHandler: { ok, e in self.saved(ok, e, file: file, share: share) })
    }

    private func saveInAlbum(_ file: URL, share: Bool) {
        let opts = PHFetchOptions()
        opts.predicate = NSPredicate(format: "title = %@", "TrustTalk")
        let existing = PHAssetCollection.fetchAssetCollections(with: .album, subtype: .any, options: opts).firstObject
        PHPhotoLibrary.shared().performChanges({
            guard let req = PHAssetChangeRequest.creationRequestForAssetFromVideo(atFileURL: file), let ph = req.placeholderForCreatedAsset else { return }
            let album: PHAssetCollectionChangeRequest?
            if let c = existing { album = PHAssetCollectionChangeRequest(for: c) }
            else { album = PHAssetCollectionChangeRequest.creationRequestForAssetCollection(withTitle: "TrustTalk") }
            album?.addAssets([ph] as NSArray)
        }, completionHandler: { ok, e in self.saved(ok, e, file: file, share: share) })
    }

    private func saved(_ ok: Bool, _ e: Error?, file: URL, share: Bool) {
        if !ok {
            finishExport("window.onExport && onExport({ok:false,err:\(Self.q(e?.localizedDescription ?? "save failed"))})"); return
        }
        finishExport("window.onExport && onExport({ok:true});(typeof toast==='function')&&toast((typeof tr==='function')?tr('انحفظ ✔'):'Saved ✔')")
        guard share else {
            DispatchQueue.main.asyncAfter(deadline: .now() + 0.8) { [weak self] in
                guard let s = self, !s.store.adFree else { return }
                s.ads.showInterstitial()
            }
            return
        }
        DispatchQueue.main.async {
            let vc = UIActivityViewController(activityItems: [file], applicationActivities: nil)
            vc.popoverPresentationController?.sourceView = self.view
            self.present(vc, animated: true)
        }
    }

    /// Runs inside the page: draws every distinct caption state with the page's own canvas renderer (drawSeg)
    /// at the output size and posts them as PNG keyframes, then asks native to burn them into the video.
    static let exportJS = """
    window.__ttExport = async function(specStr, share){
      const post = window.Android._post;
      try {
        const spec = JSON.parse(specStr);
        const vw = video.w || 1080, vh = video.h || 1920;
        const sc = Math.min(1, 1920 / Math.max(vw, vh));
        const W = Math.round(vw * sc) & ~1, H = Math.round(vh * sc) & ~1;
        const dur = (video.dur && isFinite(video.dur)) ? video.dur : (V.duration || 0);
        const L = spec.segs || segs, fps = 30, style = S.style;
        const ow = C.width, oh = C.height;
        C.width = W; C.height = H;
        post('exportBegin');
        let last = null, n = 0;
        const total = Math.ceil(dur * fps) + 1;
        for (let f = 0; f < total; f++) {
          const t = f / fps;
          let si = -1;
          for (let i = 0; i < L.length; i++) if (t >= L[i].start && t < L[i].end + .15) { si = i; break; }
          let key = '-';
          if (si >= 0) {
            const ws = L[si].words; let cur = -1, spoken = 0;
            ws.forEach((w, i) => { if (t >= w.start) spoken = i + 1; if (t >= w.start && t < w.end) cur = i; });
            if (cur < 0 && spoken > 0) cur = Math.min(spoken - 1, ws.length - 1);
            let b = 0;
            if (style === 'pop' && cur >= 0) { const dt = t - ws[cur].start; b = dt < .05 ? 0 : dt < .1 ? 1 : dt < .16 ? 2 : 3; }
            key = si + ':' + cur + ':' + spoken + ':' + b;
          }
          if (key !== last) {
            last = key;
            X.clearRect(0, 0, W, H);
            if (si >= 0) drawSeg(L[si], t, W, H);
            if (spec.mark) { X.save(); X.font = `600 ${Math.round(W * .028)}px system-ui`; X.fillStyle = 'rgba(255,255,255,.55)'; X.textAlign = 'right'; X.textBaseline = 'alphabetic'; X.fillText('TrustTalk Captions', W - W * .03, H - H * .025); X.restore(); }
            post('exportFrame', [t, C.toDataURL('image/png').split(',')[1]]);
            n++;
          }
          if (f % 30 === 0) {
            window.onExport && onExport({ progress: Math.round(f / total * 30) });
            await new Promise(r => setTimeout(r, 0));
          }
        }
        C.width = ow; C.height = oh;
        try { layout(); } catch (e) {}
        post('exportGo', [W, H, !!share, n]);
      } catch (e) {
        try { layout(); } catch (_) {}
        post('exportFail');
        window.onExport && onExport({ ok: false, err: String(e) });
      }
    };
    """
}
