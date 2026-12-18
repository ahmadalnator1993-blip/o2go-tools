import UIKit
import WebKit

/// Hosts the shared «حلقات» web UI (same files as Android) in a WKWebView served from app://local/assets/.
/// A JS shim defines window.HalaqatNative exactly like Android's JavascriptInterface; calls arrive in userContentController.
final class MainViewController: UIViewController, WKScriptMessageHandler, WKNavigationDelegate, WKUIDelegate {
    private var web: WKWebView!
    private var store: Store!
    private var ads: Ads!
    private let schemes = SchemeHandler()
    private var pageReady = false
    private var pendingJs: [String] = []
    private var backgroundAt: Date?
    private var firstRun = !UserDefaults.standard.bool(forKey: "h_ran")
    var launchLink: String?

    override var preferredStatusBarStyle: UIStatusBarStyle { .lightContent }
    override var supportedInterfaceOrientations: UIInterfaceOrientationMask { .portrait }

    override func viewDidLoad() {
        super.viewDidLoad()
        UserDefaults.standard.set(true, forKey: "h_ran")
        view.backgroundColor = UIColor(red: 0.043, green: 0.039, blue: 0.059, alpha: 1)
        store = Store()
        ads = Ads(host: self)
        ads.vip = store.vip
        store.onChange = { [weak self] in guard let s = self else { return }; s.ads.vip = s.store.vip; s.pushStore() }
        store.onCoins = { [weak self] id, token in self?.js("H.onPurchased(\(Self.q(id)),\(Self.q(token)))") }
        store.onFail = { [weak self] why in self?.js("H.onPurchaseFailed(\(Self.q(why)))") }
        ads.onReady = { [weak self] in
            guard let s = self else { return }
            // app-open on a normal cold start — never on the first launch or when opened from a link
            if !s.firstRun && s.launchLink == nil { DispatchQueue.main.asyncAfter(deadline: .now() + 2.5) { s.ads.maybeAppOpen() } }
            s.pushStore()
        }

        let cfg = WKWebViewConfiguration()
        cfg.allowsInlineMediaPlayback = true
        cfg.mediaTypesRequiringUserActionForPlayback = []
        cfg.setURLSchemeHandler(schemes, forURLScheme: SchemeHandler.scheme)
        let uc = WKUserContentController()
        uc.add(self, name: "h")
        uc.addUserScript(WKUserScript(source: Self.shim(), injectionTime: .atDocumentStart, forMainFrameOnly: true))
        cfg.userContentController = uc
        web = WKWebView(frame: .zero, configuration: cfg)
        web.translatesAutoresizingMaskIntoConstraints = false
        web.isOpaque = false
        web.backgroundColor = view.backgroundColor
        web.scrollView.backgroundColor = view.backgroundColor
        web.scrollView.contentInsetAdjustmentBehavior = .never
        web.scrollView.bounces = false
        web.navigationDelegate = self
        web.uiDelegate = self
        view.addSubview(web)
        NSLayoutConstraint.activate([
            web.leadingAnchor.constraint(equalTo: view.leadingAnchor),
            web.trailingAnchor.constraint(equalTo: view.trailingAnchor),
            web.topAnchor.constraint(equalTo: view.safeAreaLayoutGuide.topAnchor),
            web.bottomAnchor.constraint(equalTo: view.safeAreaLayoutGuide.bottomAnchor),
        ])
        if let u = URL(string: SchemeHandler.base + "/assets/index.html") { web.load(URLRequest(url: u)) }
    }

    override func viewDidAppear(_ animated: Bool) {
        super.viewDidAppear(animated)
        DispatchQueue.main.asyncAfter(deadline: .now() + 1.5) { [weak self] in self?.ads.start() }
    }

    func didEnterBackground() { backgroundAt = Date() }

    func willEnterForeground() {
        Task { await store.refresh() }
        if pageReady { js("H.onResume()") }
        if let b = backgroundAt, Date().timeIntervalSince(b) > 60 { DispatchQueue.main.asyncAfter(deadline: .now() + 0.4) { [weak self] in self?.ads.maybeAppOpen() } }
        backgroundAt = nil
    }

    func openLink(_ url: String) { js("H.onDeepLink(\(Self.q(url)))") }

    /* ---------------- navigation: everything outside the app opens in Safari ---------------- */
    func webView(_ webView: WKWebView, decidePolicyFor a: WKNavigationAction, decisionHandler: @escaping (WKNavigationActionPolicy) -> Void) {
        guard let u = a.request.url else { decisionHandler(.cancel); return }
        if u.scheme == SchemeHandler.scheme { decisionHandler(.allow); return }
        if a.navigationType == .linkActivated || a.targetFrame?.isMainFrame == true {
            if u.scheme == "https" { UIApplication.shared.open(u) }
            decisionHandler(.cancel); return
        }
        decisionHandler(.allow)
    }

    func webViewWebContentProcessDidTerminate(_ webView: WKWebView) { pageReady = false; webView.reload() }

    /* ---------------- JS bridge ---------------- */
    static func shim() -> String {
        let lang = Locale.preferredLanguages.first.map { String($0.prefix(2)) } ?? "ar"
        return """
        (function(){
          const post = (m, a) => window.webkit.messageHandlers.h.postMessage({ m: m, a: a || [] });
          const f = m => (...a) => post(m, a.map(x => x == null ? '' : String(x)));
          window.HalaqatNative = {
            lang: () => '\(lang)',
            ready: f('ready'), rewarded: f('rewarded'), interstitial: f('interstitial'),
            buy: f('buy'), consume: f('consume'), restore: f('restore'), manage: f('manage'),
            privacyOptions: f('privacyOptions'), follow: f('follow'), notify: f('notify'),
            share: f('share'), open: f('open'), haptic: f('haptic')
          };
        })();
        """
    }

    func userContentController(_ uc: WKUserContentController, didReceive message: WKScriptMessage) {
        guard let body = message.body as? [String: Any], let m = body["m"] as? String else { return }
        let a = (body["a"] as? [Any] ?? []).map { "\($0)" }
        let a0 = a.first ?? ""
        switch m {
        case "ready":
            pageReady = true
            for c in pendingJs { web.evaluateJavaScript("try{\(c)}catch(e){}", completionHandler: nil) }
            pendingJs.removeAll()
            pushStore()
            if let l = launchLink { launchLink = nil; openLink(l) }
            Task { await store.refresh() }
        case "rewarded":
            ads.showRewarded { [weak self] ok in self?.js("H.onReward(\(Self.q(a0)),\(ok))") }
        case "interstitial": ads.showInterstitial()
        case "buy": Task { await store.buy(a0) }
        case "consume": store.consume(a0)
        case "restore": Task { await store.restore() }
        case "manage": store.manage(from: self)
        case "privacyOptions": ads.privacyOptions()
        case "follow": UserDefaults.standard.set(a0, forKey: "h_follow"); Notify.scheduleBackgroundCheck()
        case "notify": Notify.setEnabled(a0 == "true")
        case "share":
            let vc = UIActivityViewController(activityItems: [a0], applicationActivities: nil)
            vc.popoverPresentationController?.sourceView = view
            present(vc, animated: true)
        case "open": if a0.hasPrefix("https://"), let u = URL(string: a0) { UIApplication.shared.open(u) }
        case "haptic": UIImpactFeedbackGenerator(style: .light).impactOccurred()
        default: break
        }
    }

    private func pushStore() {
        var o: [String: Any] = ["vip": store.vip, "prices": store.prices(), "platform": "ios",
                                "version": Bundle.main.infoDictionary?["CFBundleShortVersionString"] as? String ?? "1.0.0",
                                "privacyOptions": ads.canShowPrivacyOptions]
        if o["prices"] == nil { o["prices"] = [String: String]() }
        guard let d = try? JSONSerialization.data(withJSONObject: o), let j = String(data: d, encoding: .utf8) else { return }
        js("H.onStore(\(j))")
    }

    /// Calls into the page; queued until the page says it's ready.
    func js(_ code: String) {
        DispatchQueue.main.async { [weak self] in
            guard let s = self else { return }
            if !s.pageReady { s.pendingJs.append(code); return }
            s.web?.evaluateJavaScript("try{\(code)}catch(e){}", completionHandler: nil)
        }
    }

    static func q(_ s: String) -> String {
        guard let d = try? JSONSerialization.data(withJSONObject: [s]), let j = String(data: d, encoding: .utf8) else { return "\"\"" }
        return String(j.dropFirst().dropLast())
    }
}
