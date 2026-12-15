import UIKit
import WebKit
import StoreKit

/// Hosts the shared Run from Mom game (Web/index.html, the same page as Android) in a WKWebView.
/// A small JS shim exposes `window.Android`, so the page runs unchanged; native calls arrive here.
final class GameViewController: UIViewController, WKScriptMessageHandler, WKNavigationDelegate, WKUIDelegate {
    private var web: WKWebView!
    private var ads: Ads!
    private var store: Store!
    private let haptic = UIImpactFeedbackGenerator(style: .light)
    static let bg = UIColor(red: 0.106, green: 0.098, blue: 0.188, alpha: 1)

    override var prefersStatusBarHidden: Bool { true }
    override var supportedInterfaceOrientations: UIInterfaceOrientationMask { .portrait }
    override var prefersHomeIndicatorAutoHidden: Bool { true }

    override func viewDidLoad() {
        super.viewDidLoad()
        view.backgroundColor = Self.bg
        let cfg = WKWebViewConfiguration()
        cfg.allowsInlineMediaPlayback = true
        cfg.mediaTypesRequiringUserActionForPlayback = []
        cfg.websiteDataStore = .default()
        let uc = WKUserContentController()
        uc.add(WeakHandler(self), name: "rfm")
        uc.addUserScript(WKUserScript(source: Self.shim, injectionTime: .atDocumentStart, forMainFrameOnly: true))
        cfg.userContentController = uc
        web = WKWebView(frame: .zero, configuration: cfg)
        web.translatesAutoresizingMaskIntoConstraints = false
        web.isOpaque = false
        web.backgroundColor = Self.bg
        web.scrollView.backgroundColor = Self.bg
        web.scrollView.isScrollEnabled = false
        web.scrollView.bounces = false
        web.scrollView.contentInsetAdjustmentBehavior = .never
        web.allowsLinkPreview = false
        web.navigationDelegate = self
        web.uiDelegate = self
        view.addSubview(web)
        let g = view.safeAreaLayoutGuide
        NSLayoutConstraint.activate([
            web.leadingAnchor.constraint(equalTo: view.leadingAnchor),
            web.trailingAnchor.constraint(equalTo: view.trailingAnchor),
            web.topAnchor.constraint(equalTo: g.topAnchor),
            web.bottomAnchor.constraint(equalTo: g.bottomAnchor)
        ])
        ads = Ads(host: self)
        ads.onResult = { [weak self] tag, ok, why in self?.call("window.onRewardResult && onRewardResult(\(Self.q(tag)),\(ok),\(Self.q(why)))") }
        store = Store()
        store.send = { [weak self] js in self?.call(js) }
        if let dir = Bundle.main.url(forResource: "Web", withExtension: nil) {
            web.loadFileURL(dir.appendingPathComponent("index.html"), allowingReadAccessTo: dir)
        }
        let nc = NotificationCenter.default
        nc.addObserver(self, selector: #selector(pause), name: UIApplication.willResignActiveNotification, object: nil)
        nc.addObserver(self, selector: #selector(resume), name: UIApplication.didBecomeActiveNotification, object: nil)
    }

    override func viewDidAppear(_ animated: Bool) {
        super.viewDidAppear(animated)
        ads.start()
    }

    @objc private func pause() { call("window.onAppPause && onAppPause()") }
    @objc private func resume() { call("window.onAppResume && onAppResume()") }

    func webView(_ webView: WKWebView, didFinish navigation: WKNavigation!) { store.start() }

    static let shim = """
    (function(){
      const post = (m, a) => { try { webkit.messageHandlers.rfm.postMessage({ m: m, a: a || [] }); } catch (e) {} };
      window.RFM_IOS = true;
      window.__rfmPrices = window.__rfmPrices || {};
      window.Android = {
        showRewarded: tag => post('showRewarded', [String(tag)]),
        buy: sku => post('buy', [String(sku)]),
        getPrice: sku => window.__rfmPrices[sku] || '',
        restore: () => post('restore'),
        privacyOptions: () => post('privacyOptions'),
        shareFile: (b64, mime, name, text) => post('shareFile', [b64, mime, name, text || '']),
        askReview: () => post('askReview'),
        askNotifications: () => post('askNotifications'),
        scheduleReminders: json => post('scheduleReminders', [String(json)]),
        logEvent: (name, json) => {},
        vibrate: ms => post('vibrate', [Number(ms) || 10])
      };
    })();
    """

    func userContentController(_ uc: WKUserContentController, didReceive message: WKScriptMessage) {
        guard let body = message.body as? [String: Any], let m = body["m"] as? String else { return }
        let a = body["a"] as? [Any] ?? []
        func s(_ i: Int) -> String { i < a.count ? (a[i] as? String ?? "") : "" }
        switch m {
        case "showRewarded": ads.showRewarded(tag: s(0))
        case "buy": store.buy(s(0))
        case "restore": store.restore(announce: true)
        case "privacyOptions": ads.privacyOptions()
        case "shareFile": share(b64: s(0), mime: s(1), name: s(2), text: s(3))
        case "vibrate": haptic.impactOccurred()
        case "askReview": askReview()
        case "askNotifications": Reminders.ask()
        case "scheduleReminders": Reminders.schedule(s(0))
        default: break
        }
    }

    /// The App Store rating card. Apple decides whether it shows (at most 3 times a year).
    private func askReview() {
        DispatchQueue.main.async { [weak self] in
            guard let scene = self?.view.window?.windowScene else { return }
            SKStoreReviewController.requestReview(in: scene)
        }
    }

    /// Saves the picture or video the game made and opens the iPhone share sheet.
    private func share(b64: String, mime: String, name: String, text: String) {
        guard let data = Data(base64Encoded: b64, options: .ignoreUnknownCharacters) else { return }
        let safe = name.replacingOccurrences(of: "[^A-Za-z0-9._-]", with: "_", options: .regularExpression)
        let url = FileManager.default.temporaryDirectory.appendingPathComponent(safe.isEmpty ? "run-from-mom.mp4" : safe)
        do { try data.write(to: url, options: .atomic) } catch { return }
        var items: [Any] = [url]
        if !text.isEmpty { items.append(text) }
        let vc = UIActivityViewController(activityItems: items, applicationActivities: nil)
        vc.popoverPresentationController?.sourceView = view
        vc.popoverPresentationController?.sourceRect = CGRect(x: view.bounds.midX, y: view.bounds.midY, width: 1, height: 1)
        present(vc, animated: true)
    }

    private func call(_ js: String) {
        DispatchQueue.main.async { [weak self] in self?.web?.evaluateJavaScript(js, completionHandler: nil) }
    }

    static func q(_ s: String) -> String {
        guard let d = try? JSONSerialization.data(withJSONObject: [s]), let j = String(data: d, encoding: .utf8) else { return "\"\"" }
        return String(j.dropFirst().dropLast())
    }

    // stay inside the game: only the bundled files may load
    func webView(_ webView: WKWebView, decidePolicyFor action: WKNavigationAction, decisionHandler: @escaping (WKNavigationActionPolicy) -> Void) {
        let scheme = action.request.url?.scheme ?? ""
        decisionHandler(["file", "about", "data", "blob"].contains(scheme) ? .allow : .cancel)
    }

    func webViewWebContentProcessDidTerminate(_ webView: WKWebView) { webView.reload() }

    func webView(_ webView: WKWebView, runJavaScriptAlertPanelWithMessage message: String, initiatedByFrame frame: WKFrameInfo, completionHandler: @escaping () -> Void) {
        let a = UIAlertController(title: nil, message: message, preferredStyle: .alert)
        a.addAction(UIAlertAction(title: "OK", style: .default) { _ in completionHandler() })
        present(a, animated: true)
    }

    func webView(_ webView: WKWebView, runJavaScriptConfirmPanelWithMessage message: String, initiatedByFrame frame: WKFrameInfo, completionHandler: @escaping (Bool) -> Void) {
        let a = UIAlertController(title: nil, message: message, preferredStyle: .alert)
        a.addAction(UIAlertAction(title: "Cancel", style: .cancel) { _ in completionHandler(false) })
        a.addAction(UIAlertAction(title: "OK", style: .default) { _ in completionHandler(true) })
        present(a, animated: true)
    }
}

/// Keeps WKUserContentController from holding the controller strongly.
final class WeakHandler: NSObject, WKScriptMessageHandler {
    weak var target: WKScriptMessageHandler?
    init(_ t: WKScriptMessageHandler) { target = t }
    func userContentController(_ uc: WKUserContentController, didReceive message: WKScriptMessage) {
        target?.userContentController(uc, didReceive: message)
    }
}
