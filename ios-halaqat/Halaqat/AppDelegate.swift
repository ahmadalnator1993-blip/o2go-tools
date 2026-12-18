import UIKit
import UserNotifications
import BackgroundTasks

@main
final class AppDelegate: UIResponder, UIApplicationDelegate, UNUserNotificationCenterDelegate {
    var window: UIWindow?
    var main: MainViewController? { window?.rootViewController as? MainViewController }

    func application(_ application: UIApplication, didFinishLaunchingWithOptions launchOptions: [UIApplication.LaunchOptionsKey: Any]?) -> Bool {
        UNUserNotificationCenter.current().delegate = self
        Notify.registerBackgroundTask()
        let w = UIWindow(frame: UIScreen.main.bounds)
        let vc = MainViewController()
        if let u = launchOptions?[.url] as? URL { vc.launchLink = u.absoluteString }
        w.rootViewController = vc
        w.makeKeyAndVisible()
        window = w
        return true
    }

    // halaqat://series/anbar?ep=4
    func application(_ app: UIApplication, open url: URL, options: [UIApplication.OpenURLOptionsKey: Any] = [:]) -> Bool {
        guard url.scheme == "halaqat" else { return false }
        main?.openLink(url.absoluteString)
        return true
    }

    func applicationDidEnterBackground(_ application: UIApplication) {
        main?.didEnterBackground()
        Notify.scheduleDailyReminder()
        Notify.scheduleBackgroundCheck()
    }

    func applicationWillEnterForeground(_ application: UIApplication) { main?.willEnterForeground() }

    // tap on a notification
    func userNotificationCenter(_ center: UNUserNotificationCenter, didReceive response: UNNotificationResponse, withCompletionHandler done: @escaping () -> Void) {
        if let link = response.notification.request.content.userInfo["link"] as? String { main?.openLink(link) }
        done()
    }

    func userNotificationCenter(_ center: UNUserNotificationCenter, willPresent n: UNNotification, withCompletionHandler done: @escaping (UNNotificationPresentationOptions) -> Void) {
        done([.banner, .sound])
    }
}
