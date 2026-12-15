import Foundation
import UserNotifications

/// One gentle reminder a day at about 7 PM for the next week, with the rotating messages the game sends
/// (same as Android). Each call replaces the old ones, so a player who keeps playing is never reminded the same day.
enum Reminders {
    static func ask() {
        UNUserNotificationCenter.current().requestAuthorization(options: [.alert, .sound]) { _, _ in }
    }

    static func schedule(_ json: String) {
        let c = UNUserNotificationCenter.current()
        c.getNotificationSettings { s in
            guard s.authorizationStatus == .authorized || s.authorizationStatus == .provisional else { return }
            var msgs = (try? JSONSerialization.jsonObject(with: Data(json.utf8))) as? [String] ?? []
            if msgs.isEmpty { msgs = ["🩴"] }
            let ids = (1...7).map { "rfm_daily_\($0)" }
            c.removePendingNotificationRequests(withIdentifiers: ids)
            var n = UserDefaults.standard.integer(forKey: "rfm_remind_n")
            let cal = Calendar.current
            for (i, id) in ids.enumerated() {
                guard let day = cal.date(byAdding: .day, value: i + 1, to: Date()) else { continue }
                var when = cal.dateComponents([.year, .month, .day], from: day)
                when.hour = 19; when.minute = 0
                let body = UNMutableNotificationContent()
                body.body = msgs[n % msgs.count]; n += 1
                body.sound = .default
                c.add(UNNotificationRequest(identifier: id, content: body, trigger: UNCalendarNotificationTrigger(dateMatching: when, repeats: false)))
            }
            UserDefaults.standard.set(n, forKey: "rfm_remind_n")
        }
    }
}
