import Foundation

// One short-lived receipt per UTC week. Never derive it from a machine or user.
final class WeeklyReport {
    struct Payload: Codable {
        let receipt: String
        let first: Bool
        let platform: String
    }
    private struct Entry: Codable {
        let week: Int
        let payload: Payload
        var sent: Bool
        var next: Date
    }
    typealias Send = (Data, @escaping (Bool) -> Void) -> Void
    private let prefs: UserDefaults
    private let send: Send
    private let key = "weeklyReport.v1"
    private var pending = false
    private var checkAfter = Date.distantPast
    init(_ prefs: UserDefaults, send: @escaping Send = WeeklyReport.post) {
        self.prefs = prefs
        self.send = send
    }
    static func post(_ body: Data, _ done: @escaping (Bool) -> Void) {
        let configuration = URLSessionConfiguration.ephemeral
        configuration.httpCookieStorage = nil
        configuration.urlCredentialStorage = nil
        configuration.urlCache = nil
        configuration.timeoutIntervalForResource = 10
        configuration.waitsForConnectivity = false
        let session = URLSession(configuration: configuration)
        var r = URLRequest(url:URL(string:"https://n8n.daastanam.ir/webhook/deskalive-v1-report")!)
        r.httpMethod = "POST"
        r.setValue("application/json",forHTTPHeaderField:"Content-Type")
        r.httpBody = body
        session.dataTask(with:r) { data,response,error in
            struct Ack: Decodable { let accepted: Bool }
            let ack = data.flatMap { try? JSONDecoder().decode(Ack.self,from:$0) }
            let ok = error == nil && (response as? HTTPURLResponse)?.statusCode == 200 && ack?.accepted == true
            DispatchQueue.main.async { done(ok) }
        }.resume()
        session.finishTasksAndInvalidate()
    }
    func tick(visible:Bool, now:Date = Date()) {
        guard visible, !pending, now >= checkAfter else { return }
        // 1970-01-01 was Thursday. Week changes at Monday 00:00 UTC.
        let week = Int(floor((now.timeIntervalSince1970 + 259200)/604800))
        var saved = prefs.data(forKey:key).flatMap { try? JSONDecoder().decode(Entry.self,from:$0) }
        if let old = saved, old.week > week { return }
        if saved?.week != week {
            let first = saved.map { !$0.sent && $0.payload.first } ?? true
            let id = UUID().uuidString.lowercased().replacingOccurrences(of:"-",with:"")
            saved = Entry(week:week,payload:Payload(receipt:id,first:first,platform:"macos"),sent:false,next:now)
        }
        guard var item = saved else { return }
        let monday = Date(timeIntervalSince1970:Double(week+1)*604800-259200)
        if item.sent { checkAfter = monday; return }
        if now < item.next { checkAfter = min(item.next,monday); return }
        item.next = now.addingTimeInterval(6*3600)
        guard let bytes = try? JSONEncoder().encode(item), let data = try? JSONEncoder().encode(item.payload) else {return}
        prefs.set(bytes,forKey:key)
        pending = true
        checkAfter = min(item.next,monday)
        send(data) { [weak self] accepted in
            guard let self = self else { return }
            self.pending = false
            guard accepted else { return }
            item.sent = true
            self.prefs.set(try? JSONEncoder().encode(item),forKey:self.key)
            self.checkAfter = monday
        }
    }
}

func testWeeklyReport() {
    let name = "DeskAlive.ReportTest."+UUID().uuidString
    let prefs = UserDefaults(suiteName:name)!
    defer { prefs.removePersistentDomain(forName:name) }
    var sent = [WeeklyReport.Payload]()
    var ok = false
    let mock: WeeklyReport.Send = { data,done in
        let keys = try! JSONSerialization.jsonObject(with:data) as! [String:Any]
        precondition(Set(keys.keys) == Set(["receipt","first","platform"]))
        sent.append(try! JSONDecoder().decode(WeeklyReport.Payload.self,from:data))
        done(ok)
    }
    let monday = Date(timeIntervalSince1970:345600+604800*2900)
    var reporter = WeeklyReport(prefs,send:mock)
    reporter.tick(visible:false,now:monday)
    precondition(sent.isEmpty)
    reporter.tick(visible:true,now:monday)
    reporter = WeeklyReport(prefs,send:mock)
    reporter.tick(visible:true,now:monday.addingTimeInterval(60))
    precondition(sent.count == 1 && sent[0].first && sent[0].platform == "macos")
    ok = true
    reporter.tick(visible:true,now:monday.addingTimeInterval(21601))
    precondition(sent.count == 2 && sent[1].receipt == sent[0].receipt)
    reporter = WeeklyReport(prefs,send:mock)
    reporter.tick(visible:true,now:monday.addingTimeInterval(604799))
    precondition(sent.count == 2)
    reporter.tick(visible:true,now:monday.addingTimeInterval(604800))
    precondition(sent.count == 3 && !sent[2].first && sent[2].receipt != sent[1].receipt)
    print("PASS weekly receipts, offline retry, restart and UTC rollover (mock transport)")
}
