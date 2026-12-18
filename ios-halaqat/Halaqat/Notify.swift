import Foundation
import UserNotifications
import BackgroundTasks

/// Local notifications only (no server):
///  - daily-coins reminder: one notification for the next evening, re-planned every time the app goes to the background,
///    so it only fires if the app wasn't opened again;
///  - new episodes: iOS wakes the app now and then (BGAppRefresh); it reads the public catalog and notifies
///    when a followed series has more episodes than last time.
enum Notify {
    static let taskId = "com.techevo.halaqat.catalog"
    static var enabled: Bool { UserDefaults.standard.object(forKey: "h_notif") as? Bool ?? true }
    static var ar: Bool { (Locale.preferredLanguages.first ?? "ar").hasPrefix("ar") }

    static func setEnabled(_ on: Bool) {
        UserDefaults.standard.set(on, forKey: "h_notif")
        if on {
            UNUserNotificationCenter.current().requestAuthorization(options: [.alert, .sound, .badge]) { _, _ in }
        } else {
            UNUserNotificationCenter.current().removePendingNotificationRequests(withIdentifiers: ["daily"])
        }
    }

    static func scheduleDailyReminder() {
        let c = UNUserNotificationCenter.current()
        c.removePendingNotificationRequests(withIdentifiers: ["daily"])
        guard enabled else { return }
        let content = UNMutableNotificationContent()
        content.title = ar ? "عملاتك اليومية بانتظارك" : "Your daily coins are waiting"
        content.body = ar ? "سجّل حضورك اليوم وحافظ على سلسلتك." : "Check in today and keep your streak going."
        content.sound = .default
        content.userInfo = ["link": "halaqat://rewards"]
        var when = Calendar.current.date(bySettingHour: 20, minute: 0, second: 0, of: Date()) ?? Date()
        if when.timeIntervalSinceNow < 3 * 3600 { when = Calendar.current.date(byAdding: .day, value: 1, to: when) ?? when }
        let comps = Calendar.current.dateComponents([.year, .month, .day, .hour, .minute], from: when)
        c.add(UNNotificationRequest(identifier: "daily", content: content, trigger: UNCalendarNotificationTrigger(dateMatching: comps, repeats: false)))
    }

    static func registerBackgroundTask() {
        BGTaskScheduler.shared.register(forTaskWithIdentifier: taskId, using: nil) { task in
            scheduleBackgroundCheck()
            let job = Task { await checkNewEpisodes(); task.setTaskCompleted(success: true) }
            task.expirationHandler = { job.cancel() }
        }
    }

    static func scheduleBackgroundCheck() {
        guard enabled else { return }
        let r = BGAppRefreshTaskRequest(identifier: taskId)
        r.earliestBeginDate = Date(timeIntervalSinceNow: 3 * 3600)
        try? BGTaskScheduler.shared.submit(r)
    }

    /// follow = {"url": catalog url, "series": {"anbar": known episode count}, "ar": true}
    static func checkNewEpisodes() async {
        guard enabled,
              let f = UserDefaults.standard.string(forKey: "h_follow")?.data(using: .utf8),
              let follow = try? JSONSerialization.jsonObject(with: f) as? [String: Any],
              let urlS = follow["url"] as? String, urlS.hasPrefix("https://"),
              let known = follow["series"] as? [String: Any], !known.isEmpty,
              let url = URL(string: urlS + "?t=\(Int(Date().timeIntervalSince1970 / 600))"),
              let (data, _) = try? await URLSession.shared.data(from: url),
              let cat = try? JSONSerialization.jsonObject(with: data) as? [String: Any],
              let series = cat["series"] as? [[String: Any]] else { return }
        var seen = UserDefaults.standard.dictionary(forKey: "h_notified") as? [String: Int] ?? [:]
        for s in series {
            guard let id = s["id"] as? String, known[id] != nil else { continue }
            let n = (s["episodes"] as? [[String: Any]] ?? []).filter { !(($0["video"] as? String) ?? "").isEmpty }.count
            let base = max((known[id] as? Int) ?? 0, seen[id] ?? 0)
            if n > base && base > 0 {
                let title = ar ? (s["title"] as? String ?? "") : (s["titleEn"] as? String ?? s["title"] as? String ?? "")
                let c = UNMutableNotificationContent()
                c.title = ar ? "حلقة جديدة من «\(title)»" : "New episode of \(title)"
                c.body = ar ? "نزلت الحلقة \(base + 1) الآن. شاهدها قبل أن يحرقها لك أحد!" : "Episode \(base + 1) is out now. Watch it before anyone spoils it!"
                c.sound = .default
                c.userInfo = ["link": "halaqat://series/\(id)?ep=\(base + 1)"]
                try? await UNUserNotificationCenter.current().add(UNNotificationRequest(identifier: "new-\(id)", content: c, trigger: nil))
            }
            seen[id] = max(n, seen[id] ?? 0)
        }
        UserDefaults.standard.set(seen, forKey: "h_notified")
    }
}
