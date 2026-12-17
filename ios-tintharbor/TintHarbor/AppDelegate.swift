import UIKit
import FirebaseCore
import FBSDKCoreKit

@main
final class AppDelegate: UIResponder, UIApplicationDelegate {
    var window: UIWindow?
    /// Meta SDK runs only when a real Meta app id is in Info.plist ("0" means not set up yet).
    private var metaOn: Bool {
        let id = (Bundle.main.object(forInfoDictionaryKey: "FacebookAppID") as? String) ?? ""
        return id.count > 5 && id.allSatisfy(\.isNumber)
    }
    func application(_ application: UIApplication, didFinishLaunchingWithOptions launchOptions: [UIApplication.LaunchOptionsKey: Any]?) -> Bool {
        // Firebase runs only when its config file is in the app.
        if Bundle.main.path(forResource: "GoogleService-Info", ofType: "plist") != nil { FirebaseApp.configure() }
        if metaOn { ApplicationDelegate.shared.application(application, didFinishLaunchingWithOptions: launchOptions) }
        let w = UIWindow(frame: UIScreen.main.bounds)
        w.rootViewController = GameViewController()
        w.makeKeyAndVisible()
        window = w
        return true
    }
    func application(_ app: UIApplication, open url: URL, options: [UIApplication.OpenURLOptionsKey: Any] = [:]) -> Bool {
        guard metaOn else { return false }
        return ApplicationDelegate.shared.application(app, open: url, options: options)
    }
}
