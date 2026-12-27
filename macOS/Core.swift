import Foundation

// The same point space is used by AppKit, the preview and the desktop. Convert
// from global coordinates once, before animating a particular display.
enum Monitor {
    static func local(_ mouse: CGPoint, _ screen: CGRect) -> CGPoint? {
        guard mouse.x >= screen.minX, mouse.x < screen.maxX,
              mouse.y >= screen.minY, mouse.y < screen.maxY else { return nil }
        return CGPoint(x: (mouse.x - screen.minX) / screen.width,
                       y: (screen.maxY - mouse.y) / screen.height)
    }
}

struct World: Identifiable {
    let id: Int
    let name: String
    let fa: String
    let symbol: String
    init(_ id: Int, _ name: String, _ fa: String, _ symbol: String) {
        self.id = id; self.name = name; self.fa = fa; self.symbol = symbol
    }
    static let library = [
        World(25,"Northern Lights","شفق شمالی","sparkles"),
        World(9,"Persian Gulf","خلیج فارس","sailboat"),
        World(0,"Glow Lagoon","تالاب شب‌تاب","water.waves"),
        World(16,"Polar Light","فانوس قطبی","snowflake"),
        World(22,"Snowfall","شب برفی","cloud.snow"),
        World(21,"Firefly Garden","باغ شب‌تاب","leaf"),
        World(23,"Kitten & Yarn","پیشی و کاموا","pawprint"),
        World(24,"Persian Rug","فرش ایرانی","square.grid.3x3"),
        World(11,"Liquid Glass","شیشهٔ زلال","square.on.square"),
        World(10,"Milo & Miro","میلو و میرو","face.smiling"),
        World(13,"Desk Pals","رفقای میز","pawprint.fill")
    ]
    static let pals = [13,14,15,17]
    static func lookup(_ id: Int) -> World {
        library.first { $0.id == (id == 20 ? 10 : pals.contains(id) ? 13 : id) } ?? library[0]
    }
}

struct Profile: Codable, Equatable {
    var positions: [String:CGPoint]?
    var home: CGPoint {
        get { positions?[String(scene)] ?? CGPoint(x:0.5,y:0.5) }
        set {setHome(for:scene,at:newValue)}
    }
    mutating func setHome(for kind:Int,at point:CGPoint) {
        guard kind != 13, World.pals.contains(kind) else {return}
        if positions == nil {positions = [:]}
        positions?[String(kind)] = CGPoint(x:min(1,max(0,point.x)),y:min(1,max(0,point.y)))
    }
    var scene = 25
    var style = 0
    var zoom = 0.68
    var rugX = 0.5
    var rugY = 0.5
    var wind = 0.22
    var strength = 0.8
    var schedule = false
    var day = 9
    var night = 25
    var sunrise = 7
    var sunset = 19
    func at(_ hour: Int) -> Int {
        guard schedule, sunrise != sunset else { return scene }
        let lit = sunrise < sunset ? (sunrise..<sunset).contains(hour)
                                   : hour >= sunrise || hour < sunset
        return lit ? day : night
    }
    var safe: Bool {
        let ids = Set(World.library.map { $0.id } + [14,15,17,20])
        if let places = positions {
            guard places.count <= 3, places.values.allSatisfy({ (0...1).contains($0.x) && (0...1).contains($0.y) }) else {return false}
        }
        return [scene,day,night].allSatisfy { ids.contains($0) }
            && (0...2).contains(style) && (0.25...0.95).contains(zoom)
            && [rugX,rugY,strength].allSatisfy { (0...1).contains($0) }
            && (-1...1).contains(wind) && (0..<24).contains(sunrise)
            && (0..<24).contains(sunset)
    }
}

struct Budget: Equatable {
    var paused = false
    var idle = false
    var battery = false
    var lowPower = false
    var warm = false
    var critical = false
    var reducedMotion = false
    var eco = false
    var visible = true
    var screens = 1
    var preview = false

    var fps: Int {
        if paused || critical || !visible { return 0 }
        let saver = eco || battery || lowPower || warm || reducedMotion
        if idle { return saver ? 3 : 8 }
        return min(preview ? 20 : 30, min(saver ? 12 : 30, max(6, 60 / max(screens,1))))
    }
}

struct Motion {
    var x = 0.5, y = 0.5, rest = 0.0, time = 0.0
    var eyeX = 0.0, eyeY = 0.0, smile = 0.0
    var ball = 0.68, high = 0.0, dx = -0.2, dy = 0.0
    var cat = 0.42, step = 0.0, nap = 0.0, pet = 0.0
    var fold = 0.0
    private var previous: CGPoint?
    var blink: Double {
        let phase = time.truncatingRemainder(dividingBy: 4.17)
        return max(0, 1 - abs(phase - 2.24) / 0.135)
    }
    mutating func toss(_ speed: Double) {
        dx = min(0.94,max(-0.94,speed)); dy = 1.15; nap = 0; rest = 0
    }
    mutating func advance(_ seconds: Double, _ cursor: CGPoint?, _ scene: Int) {
        let dt = min(0.36, max(0, seconds))
        time += dt
        let tx = cursor?.x ?? 0.5, ty = cursor?.y ?? 0.5
        let moved = previous != cursor
        rest = moved ? 0 : rest + dt
        let lag = 1 - exp(-dt * 8), quick = 1 - exp(-dt * 20)
        x += (tx - x) * lag; y += (ty - y) * lag
        eyeX += (max(-1,min(1,(tx-0.5)*2.2)) - eyeX) * quick
        eyeY += (max(-1,min(1,(ty-0.5)*2.2)) - eyeY) * quick
        smile += ((rest > 0.6 ? 1 : 0) - smile) * lag
        defer { previous = cursor }
        if scene == 24 {
            let target = cursor == nil ? 0.0 : max(0,min(1,(tx+ty-1.08)*2.0))
            fold += (target-fold)*lag
        }
        guard scene == 23 else { return }
        let stroked = cursor != nil && abs(tx-cat) < 0.115 && abs(ty-0.45) < 0.17
        pet += ((stroked ? 1 : 0) - pet) * lag
        if moved, let old = previous, cursor != nil, abs(old.x-ball) < 0.09,
           abs(old.y-(0.8-high)) < 0.1, abs(tx-old.x) > 0.008 {
            toss((tx-old.x)/max(dt,0.02))
        }
        nap += ((rest > 12 ? 1 : 0)-nap) * (1-exp(-dt*2))
        // Bound substeps after a stall or a change of refresh rate.
        var remaining = dt
        while remaining > 0 {
            let d = min(remaining,1.0/90); remaining -= d
            ball += dx*d; high += dy*d; dy -= d*3.1
            dx *= exp(-d*(high > 0 ? 0.45 : 1.8))
            if high < 0 { high = 0; dy = abs(dy) > 0.22 ? -dy*0.58 : 0 }
            if ball < 0.075 || ball > 0.925 { dx *= -0.74; ball = min(0.925,max(0.075,ball)) }
            let pace = (ball-cat) * (1-nap)*(1-pet)
            if abs(pace) > 0.123 {
                let delta = min(0.23,max(-0.23,pace*1.4))*d
                cat = min(0.82,max(0.18,cat+delta)); step += abs(delta)*69
            } else if rest < 8 && abs(dx)<0.04 && pet<0.1 && abs(ball-cat)<0.13 {
                dx = cat > 0.5 ? -0.66 : 0.66; dy = 0.55
            }
        }
    }
}
