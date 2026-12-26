import AppKit
import QuartzCore

// Heights live in design points, independent of backing scale or refresh rate.
// A pass clears only the bins crossed since the previous tick, even at 3 Hz.
struct Snowfall {
    static let count = 64
    var banks = Array(repeating:0.0,count:count+1)
    var wait = 12.0
    var truck = 1.12
    var moving = false
    var passes = 0
    var time = 0.0
    var drift = 0.0
    var wind = 0.0
    mutating func advance(_ dt: Double, _ strength: Double, _ direction: Double, _ span: Double) {
        let d = min(0.36,max(0,dt))
        time += d
        wind += (direction-wind)*(1-exp(-2.7*d))
        drift += d*wind
        if strength>0 {
            for j in banks.indices {
                let x = Double(j)
                let contour = 0.82+0.12*sin(0.39*x)+0.06*cos(0.68*x)
                banks[j] = min(17*contour,banks[j]+strength*d*contour*1.52)
            }
            if !moving {
                wait -= d
                if wait <= 0 { moving = true; truck = 1.12; passes += 1 }
            }
        }
        guard moving else { return }
        let old = truck
        truck -= d/max(5,min(14,span/150))
        for j in banks.indices {
            let x = Double(j)/Double(Self.count)
            if x >= truck-0.007 && x < old+0.007 { banks[j] = 0 }
        }
        if truck < -0.18 {
            moving = false
            wait = 36+Double((passes*13)%16)
        }
    }
}

extension Canvas {
    func winter(_ p: Profile, _ eco: Bool, _ dt: Double) {
        let s = unit
        snow.advance(dt,p.strength,p.wind,width/s)
        let t = snow.time
        let capacity = 76
        let count = p.strength==0 ? 0 : max(6,Int((eco ? 34 : 76)*p.strength))
        for i in 0..<capacity {
            let key = "flake\(i)"
            guard i < count else { nodes[key]?.isHidden = true; continue }
            let n = Double(i+1)
            let z = (n*0.56984029).truncatingRemainder(dividingBy:1)
            let seed = (n*0.75487766).truncatingRemainder(dividingBy:1)
            let rate = 0.035+0.079*z*z
            let y = (seed+t*rate).truncatingRemainder(dividingBy:1)
            let wobble = 11*sin(0.96*t+n)+5*cos(1.34*t+4*n)
            let raw = width*((n*0.41421356).truncatingRemainder(dividingBy:1)) +
                      s*(wobble+snow.drift*(18+66*z)+8*sin(t*0.57)*z)
            let x = raw-width*floor(raw/width)
            let bin = min(Snowfall.count,max(0,Int(Double(Snowfall.count)*x/width)))
            let ground = height-s*snow.banks[bin]
            let dy = y*(ground+10*s)-7*s
            let dx = x-motion.x*width
            let distance = hypot(dx,dy-motion.y*height)
            let push = max(0,1-distance/(63*s))
            let repel = (dx < 0 ? -1.0 : 1.0)*push*push*20*s
            let r = (1.3+3.9*z*z)*s
            let opacity = (0.42+0.55*z)*min(1,y*32)*min(1,(1-y)*57)
            let f = disc(key,x+repel,dy,r,r,0xf5fbff,opacity)
            f.isHidden = false
        }
        let path = CGMutablePath()
        path.move(to:CGPoint(x:0,y:height))
        var previous = CGPoint(x:0,y:height-s*snow.banks[0])
        path.addLine(to:previous)
        for j in 1...Snowfall.count {
            let q = CGPoint(x:width*Double(j)/Double(Snowfall.count),y:height-s*snow.banks[j])
            path.addQuadCurve(to:CGPoint(x:(previous.x+q.x)/2,y:(previous.y+q.y)/2),control:previous)
            previous = q
        }
        path.addLine(to:previous)
        path.addLine(to:CGPoint(x:width,y:height))
        path.closeSubpath()
        let bank = item("bank",shape:true) as! CAShapeLayer
        bank.anchorPoint = .zero; bank.position = .zero; bank.bounds = layer.bounds
        bank.path = path; bank.fillColor = color(0xe4f4ff,0.97)
        let blade = snow.truck*width
        let truck = put("plow",blade+30*s,height-24*s,80*s,48*s,
                        sin(t*14)>0 ? "plow1.png" : "plow0.png")
        truck.isHidden = !snow.moving
        for i in 0..<8 {
            let key = "spray\(i)"
            if !snow.moving || (eco && i>=3) {nodes[key]?.isHidden = true;continue}
            let u = (t*2.7+Double(i)*0.382).truncatingRemainder(dividingBy:1)
            let y = (3+sin(u*Double.pi)*(9+Double(i)))*s
            let f = disc(key,blade-u*21*s,height-y,s*3,s*3,0xf4fbff,1-u)
            f.isHidden = false
        }
    }
}
