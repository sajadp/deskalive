import AppKit

enum FinderLayout {
    // Finder uses the top left of the primary screen. Do not query file names
    // or paths. Return coordinates only, on a user-initiated refresh.
    static func parse(_ text:String, primaryTop:CGFloat, screen:CGRect) -> [CGPoint] {
        var result = [CGPoint]()
        for line in text.split(whereSeparator:{ $0.isNewline }) {
            let pair = line.split(separator:",")
            guard pair.count == 2, let x = Double(pair[0]), let y = Double(pair[1]),
                  let point = Monitor.local(CGPoint(x:x,y:primaryTop-y),screen) else { continue }
            if !result.contains(point) { result.append(point) }
            if result.count == 80 {break}
        }
        return result
    }
    static func request() -> String? {
        let source = """
        with timeout of 4 seconds
            tell application "Finder" to set coords to desktop position of every item of desktop
        end timeout
        set resultText to ""
        repeat with pt in coords
            try
                set xx to (item 1 of pt) as integer
                set yy to (item 2 of pt) as integer
                set resultText to resultText & (xx as text) & "," & (yy as text) & linefeed
            end try
        end repeat
        return resultText
        """
        guard let script = NSAppleScript(source:source) else {return nil}
        var err: NSDictionary?
        let answer = script.executeAndReturnError(&err)
        return err == nil ? answer.stringValue : nil
    }
}

extension Store {
    func align() {
        guard let screen = screens.first(where:{screenID($0) == target}),
              let primary = screens.first else {return}
        guard let reply = FinderLayout.request() else {
            hint = local("Finder is unavailable. The current layout was kept.","دسترسی به Finder ممکن نشد. چیدمان حفظ شد.")
            return
        }
        let points = FinderLayout.parse(reply,primaryTop:primary.frame.maxY,screen:screen.frame)
        guard !points.isEmpty else {
            hint = local("No Finder icons detected on this display.","آیکنی روی این نمایشگر پیدا نشد.")
            return
        }
        anchors[target] = points
        hint = local("Aligned to \(points.count) icons. Refresh after moving them.","چیدمان با \(points.count) آیکن هماهنگ شد. پس از جابه‌جایی دوباره بزن.")
        apply()
    }
    func resetLayout() {
        anchors[target] = nil;hint = "";apply()
    }
}
