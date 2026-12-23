import AppKit
import CoreImage
import QuartzCore
import ImageIO

let art = Bundle.main.resourceURL!.appendingPathComponent("Art")
func color(_ rgb: Int, _ a: Double = 1) -> CGColor {
    CGColor(red: Double(rgb >> 16 & 255)/255, green: Double(rgb >> 8 & 255)/255,
            blue: Double(rgb & 255)/255, alpha: a)
}

enum Images {
    static let cache: NSCache<NSString, CGImage> = {
        let cache = NSCache<NSString, CGImage>()
        cache.totalCostLimit = 24 * 1024 * 1024
        cache.countLimit = 80
        return cache
    }()
    static func get(_ file: String) -> CGImage? {
        if let image = cache.object(forKey: file as NSString) { return image }
        guard let src = CGImageSourceCreateWithURL(art.appendingPathComponent(file) as CFURL, nil),
              let img = CGImageSourceCreateImageAtIndex(src, 0, nil) else { return nil }
        cache.setObject(img, forKey: file as NSString, cost: img.bytesPerRow * img.height)
        return img
    }
}

// Files are memory mapped. Decode only the pose currently visible, never a
// sequence of full-screen frames. The crop origin is from models/scene.js.
final class Poses {
    let data: Data
    let offsets: [Range<Int>]
    init?(_ id: Int) {
        guard let bytes = try? Data(contentsOf: art.appendingPathComponent("\(id).bin"),options:.mappedIfSafe) else { return nil }
        var index = 0, table = [Range<Int>]()
        while index + 4 <= bytes.count {
            var length = 0
            for i in 0..<4 { length |= Int(bytes[index+i]) << (i*8) }
            index += 4
            guard length > 0, length <= bytes.count - index else { return nil }
            table.append(index..<(index+length)); index += length
        }
        guard index == bytes.count, table.count == (id == 13 ? 1 : 590) else { return nil }
        data = bytes; offsets = table
    }
    func frame(_ i: Int) -> CGImage? {
        guard offsets.indices.contains(i),
              let src = CGImageSourceCreateWithData(data.subdata(in: offsets[i]) as CFData,nil)
        else { return nil }
        return CGImageSourceCreateImageAtIndex(src,0,nil)
    }
}

final class Canvas {
    let layer = CALayer()
    var nodes = [String:CALayer]()
    var motion = Motion()
    private var pose: Poses?
    private var lastPose = -1
    private var scene = -1
    private var lastPhoto: URL?
    private var backdrop: CGImage?
    private var photo: CGImage?
    private var blurred: CGImage?
    var icons: [CGPoint]? { didSet { if icons != oldValue { clear() } } }
    private var ripple = 0.0, origin = CGPoint.zero
    private var lastMouse: CGPoint?
    var width = 0.0, height = 0.0, unit = 1.0
    var id: Int { scene }
    init() {
        layer.isGeometryFlipped = true
        layer.masksToBounds = true
        layer.backgroundColor = color(0x11172b)
        layer.actions = ["contents": NSNull(), "bounds": NSNull(), "position": NSNull()]
    }
    func clear() {
        layer.sublayers = nil; nodes.removeAll()
        pose = nil; backdrop = nil; photo = nil; blurred = nil; lastPhoto = nil
        motion = Motion(); scene = -1; lastPose = -1
        swimmer = .zero; heading = 0; lastSwim = 0
        lastMouse = nil; ripple = 0
    }
    func item(_ key: String, _ parent: CALayer? = nil, shape: Bool = false) -> CALayer {
        if let node = nodes[key] { return node }
        let node: CALayer = shape ? CAShapeLayer() : CALayer()
        node.name = key
        (parent ?? layer).addSublayer(node)
        nodes[key] = node
        return node
    }
    @discardableResult
    func put(_ key: String, _ x: Double, _ y: Double, _ w: Double, _ h: Double,
             _ file: String? = nil, _ rad: Double = 0, parent: CALayer? = nil) -> CALayer {
        let l = item(key,parent)
        l.bounds = CGRect(x:0,y:0,width:w,height:h)
        l.position = CGPoint(x:x,y:y)
        l.setAffineTransform(CGAffineTransform(rotationAngle:rad))
        if let file = file, l.name != file || l.contents == nil {
            l.contents = Images.get(file); l.name = file
        }
        return l
    }
    @discardableResult
    func disc(_ key: String, _ x: Double, _ y: Double, _ w: Double, _ h: Double,
              _ rgb: Int, _ alpha: Double = 1, parent: CALayer? = nil) -> CALayer {
        let l = put(key,x,y,w,h,parent:parent)
        l.cornerRadius = min(w,h)/2
        l.backgroundColor = color(rgb,alpha)
        return l
    }
    func light(_ key: String, _ x: Double, _ y: Double, _ r: Double, _ rgb: Int, _ alpha: Double) {
        let l = disc(key,x,y,r,r,rgb)
        l.opacity = Float(max(0,min(1,alpha)))
        l.shadowColor = color(rgb); l.shadowOpacity = 1
        l.shadowRadius = r*1.6; l.shadowOffset = .zero
        l.shadowPath = CGPath(ellipseIn:l.bounds,transform:nil)
    }
    func stroke(_ key: String, _ path: CGPath, _ rgb: Int, _ w: Double) {
        let l = item(key,shape:true) as! CAShapeLayer
        l.anchorPoint = .zero; l.position = .zero; l.bounds = layer.bounds
        l.path = path; l.fillColor = nil; l.lineWidth = w
        l.strokeColor = color(rgb); l.lineCap = .round
    }
    func draw(_ size: CGSize, _ p: Profile, _ cursor: CGPoint?, _ dt: Double,
              eco: Bool, background: URL? = nil) {
        guard size.width > 0, size.height > 0 else { return }
        CATransaction.begin(); CATransaction.setDisableActions(true)
        defer { CATransaction.commit() }
        if scene != p.scene {
            clear(); scene = p.scene
            if [10,13,20].contains(scene) {
                pose = Poses(scene); backdrop = pose?.frame(0)
            } else {
                let tiles = icons != nil && [0,9,16].contains(scene)
                backdrop = Images.get((tiles ? "sea" : "world") + "\(scene).jpg")
            }
        }
        if lastPhoto != background {
            lastPhoto = background; photo = nil; blurred = nil
            if let url = background, let src = CGImageSourceCreateWithURL(url as CFURL,nil) {
                let opts: [CFString:Any] = [kCGImageSourceCreateThumbnailFromImageAlways:true,
                    kCGImageSourceThumbnailMaxPixelSize:2048,kCGImageSourceCreateThumbnailWithTransform:true]
                photo = CGImageSourceCreateThumbnailAtIndex(src,0,opts as CFDictionary)
                if scene == 11 {
                    // Reuse a single edge-clamped, low-resolution Gaussian pass
                    // across panes. Never run the filter on a pointer event.
                    var small = opts
                    small[kCGImageSourceThumbnailMaxPixelSize] = 640
                    if let sample = CGImageSourceCreateThumbnailAtIndex(src,0,small as CFDictionary) {
                        let input = CIImage(cgImage:sample)
                        let radius = max(1.0,Double(max(sample.width,sample.height))*0.009)
                        let result = input.clampedToExtent()
                            .applyingFilter("CIGaussianBlur",parameters:[kCIInputRadiusKey:radius])
                            .cropped(to:input.extent)
                        let context = CIContext(options:[.useSoftwareRenderer:true,.cacheIntermediates:false])
                        blurred = context.createCGImage(result,from:input.extent) ?? sample
                    }
                }
            }
        }
        width = size.width; height = size.height
        unit = min(height/540,width/620)
        layer.frame = CGRect(origin:.zero,size:size)
        motion.advance(dt,cursor,scene)
        if let c = cursor, c != lastMouse, motion.time - ripple > 0.95 {
            ripple = motion.time; origin = c
        }
        lastMouse = cursor
        let paper = put("paper",width/2,height/2,width,height)
        paper.contents = photo ?? backdrop
        paper.contentsGravity = .resizeAspectFill
        if pose != nil { face(); return }
        switch scene {
        case 0,9,16: water(p)
        case 11: glass()
        case 21,22: weather(p,eco)
        case 23: kitten()
        case 24: rug(p)
        case 25: aurora(p)
        default: break
        }
    }
    func updatePose(_ index: Int, _ x: Double, _ y: Double, _ s: Double) {
        let head = put("head",x,y-46*s,352*s,416*s)
        if lastPose != index { head.contents = pose?.frame(index); lastPose = index }
    }
    func wave() {
        let age = (motion.time-ripple)/1.65
        for i in 0..<2 {
            let t = age - Double(i)*0.18
            let r = max(1,(8+140*t)*unit)
            let l = put("wave\(i)",origin.x*width,origin.y*height,r,r)
            l.cornerRadius = r/2; l.borderColor = color(0xccffff)
            l.borderWidth = max(0.7,1.45*unit)
            l.opacity = Float(ripple > 0 && t > 0 ? max(0,0.62-t*0.62) : 0)
            l.setAffineTransform(CGAffineTransform(scaleX:1,y:scene == 25 ? 0.22 : 0.62))
        }
    }
    func water(_ p: Profile) {
        let t = motion.time, s = unit
        let fish = scene == 0
        let mult = max(width/1600,height/900)
        func pixel(_ x: Double, _ y: Double) -> CGPoint {
            CGPoint(x:width*0.5+(x-800)*mult,y:height*0.5+(y-450)*mult)
        }
        let phase = t*0.52
        let tx = motion.x*width, ty = motion.y*height
        let point = lastMouse == nil || motion.rest > 3 ? CGPoint(x:width*(0.47+0.18*cos(phase)), y:height*(0.49+0.22*sin(phase*1.3))) : CGPoint(x:tx,y:ty)
        if swimmer == .zero { swimmer = CGPoint(x:width*0.52,y:height*0.51) }
        let dx = point.x-swimmer.x, dy = point.y-swimmer.y
        let delta = min(0.25,max(0,t-lastSwim))
        let turn = atan2(dy,dx)-heading
        heading += atan2(sin(turn),cos(turn))*min(1,delta*3.6)
        let travel = min(120*s,hypot(dx,dy)*0.85)*delta
        swimmer.x += cos(heading)*travel; swimmer.y += sin(heading)*travel
        lastSwim = t
        let frame = String(Int(t*9)%8)
        let animal = put("animal",swimmer.x,swimmer.y,(fish ? 112:148)*s,(fish ? 72:84)*s,
                         (fish ? "fish":"dolphin")+frame+".png",heading)
        // Slip under land instead of swimming over the islands.
        let land = [(347.0,306.0,172.0),(1269,600,172),(485,675,115)]
        let centers = icons?.map { CGPoint(x:$0.x*width,y:$0.y*height) } ?? land.map { pixel($0.0,$0.1) }
        var fade = 1.0
        let factor = max(0.1,Double(unitForIcons))
        for (index,a) in centers.enumerated() {
            let r = icons == nil ? land[index].2*mult : 55*factor
            let dist = hypot(swimmer.x-a.x,swimmer.y-a.y)
            fade = min(fade,max(0,(dist-r)/(max(0.2,mult)*36)))
            if icons != nil {
                put("isle\(index)",a.x,a.y,235*factor,235*factor,"island\(scene).png")
            }
        }
        animal.opacity = Float(fade)
        if scene == 9, let first = centers.first {
            let a = icons == nil ? pixel(595,248) : CGPoint(x:first.x+(first.x>width/2 ? -1 : 1)*122*factor,y:first.y)
            put("ship",a.x,a.y+sin(1.3*t)*3*s,147*s,114*s,"lenj.png",0.07*sin(t*0.82))
        }
        if scene == 16 {
            let cx = width/2, cy = height/2
            let beam = item("beam",shape:true) as! CAShapeLayer
            let path = CGMutablePath()
            path.move(to:.zero);path.addLine(to:CGPoint(x:245*s,y:50*s))
            path.addLine(to:CGPoint(x:245*s,y:-50*s));path.closeSubpath()
            beam.path = path;beam.fillColor = color(0xffecad,0.24)
            beam.position = CGPoint(x:cx,y:cy)
            beam.setAffineTransform(CGAffineTransform(rotationAngle:atan2(ty-cy,tx-cx)))
            disc("rock",cx,cy+44*s,64*s,26*s,0xe6fdff)
            for i in 1...4 {
                put("stripe\(i)",cx,cy+Double(i)*9*s,(15+Double(i)*3)*s,10*s).backgroundColor = color(i%2 == 0 ? 0xffffff : 0xe75349)
            }
            disc("roof",cx,cy-8*s,24*s,8*s,0x112838)
            light("lamp",cx,cy,14*s,0xffec99,1)
            for i in 0...2 where !centers.isEmpty {
                let origin = centers[i%centers.count]
                let a = CGPoint(x:origin.x+sin(t*0.62+Double(i))*24*factor,y:origin.y+sin(t*7+Double(i))*2*factor)
                disc("bird\(i)",a.x,a.y,10*s,15*s,0x193644)
                disc("belly\(i)",a.x,a.y+2*s,6*s,8*s,0xfafcff)
            }
        }
        wave()
    }
    private var swimmer = CGPoint.zero, heading = 0.0, lastSwim = 0.0
    var unitForIcons = 1.0
    func glow(_ key:String,_ x:Double,_ y:Double,_ diameter:Double,_ tint:Int,_ strength:Double) {
        let glow: CAGradientLayer
        if let existing = nodes[key] as? CAGradientLayer { glow = existing }
        else {
            glow = CAGradientLayer()
            glow.type = .radial
            glow.startPoint = CGPoint(x:0.5,y:0.5)
            glow.endPoint = CGPoint(x:1,y:1)
            glow.colors = [color(tint,1),color(tint,0.27),color(tint,0)]
            glow.locations = [0,0.45,1]
            nodes[key] = glow; layer.addSublayer(glow)
        }
        glow.bounds = CGRect(x:0,y:0,width:diameter,height:diameter)
        glow.position = CGPoint(x:x,y:y);glow.opacity = Float(strength)
    }
    func glass() {
        if let image = photo {
            let k = max(width/Double(image.width),height/Double(image.height))
            let iw = Double(image.width)*k, ih = Double(image.height)*k
            for i in 0...2 {
                let tile = put("glass\(i)",width*([0.23,0.48,0.73][i]),height*(i == 1 ? 0.64 : 0.33),145*unit,132*unit)
                let w = tile.bounds.width, h = tile.bounds.height
                tile.contents = blurred
                tile.contentsRect = CGRect(x:(tile.frame.minX+(iw-width)/2+4)/iw,
                                           y:(tile.frame.minY+(ih-height)/2+4)/ih,
                                           width:max(1,w-8)/iw,height:max(1,h-8)/ih)
                tile.masksToBounds = true
                let shade = put("tint\(i)",w/2,h/2,w,h,parent:tile)
                shade.backgroundColor = color(0xffffff,0.14)
                tile.cornerRadius = 22*unit
                tile.backgroundColor = color(0xffffff,0.14)
                tile.borderColor = color(0xffffff,0.47);tile.borderWidth = 1.4
                tile.isHidden = false
            }
        } else { for i in 0...2 {nodes["glass\(i)"]?.isHidden = true} }
        glow("glint",motion.x*width,motion.y*height,240*unit,0xffffff,0.24)
    }
    func aurora(_ p: Profile) {
        let t = motion.time, x = motion.x - 0.5
        let paper = item("paper")
        let sx = 1.10 + 0.022*sin(t*0.34)
        paper.setAffineTransform(CGAffineTransform(scaleX:sx,y:1.11))
        paper.position = CGPoint(x:width*(0.5+0.035*x+0.018*sin(t*0.22)),y:height*(0.5+0.036*(motion.y-0.5)))
        for i in 0..<5 {
            let a = Double(i), u = 0.12+0.18*a
            let v = 0.32+0.08*sin(t*0.54+a*1.7)
            glow("light\(i)",width*(u+0.16*x),height*v,395*unit,
                 i%2 == 0 ? 0x3afae8 : 0xaf73ff,p.strength*(0.3+0.13*sin(t+a)))
        }
        if origin.y < 0.7 { ripple = 0 }
        wave()
    }
    func weather(_ p: Profile, _ eco: Bool) {
        let snow = scene == 22, t = motion.time, s = unit
        let maxCount = snow ? 72 : 13
        let count = Int((eco ? 0.4 : 1)*Double(maxCount)*max(0.1,p.strength))
        for i in 0..<maxCount {
            let key = "mote\(i)"
            if i >= count {nodes[key]?.isHidden = true; continue}
            let j = Double(i), z = (j*0.651).truncatingRemainder(dividingBy:1)
            let random = (j*0.38197).truncatingRemainder(dividingBy:1)
            if snow {
                let y = (z+t*(0.036+0.07*random)).truncatingRemainder(dividingBy:1)
                let offset = 0.02*sin(t*1.2+j) + p.wind*y*0.6
                let x = (2+random+offset).truncatingRemainder(dividingBy:1)
                let r = (1.6+random*3.6)*s
                let flake = disc(key,x*width,y*height,r,r,0xeffaff,0.38+0.55*random)
                flake.isHidden = false
                if hypot(x-motion.x,y-motion.y) < 0.08 { flake.position.x += sin(j+1)*22*s }
            } else {
                let x = i<4 ? motion.x : random
                let y = i<4 ? motion.y : 0.3+z*0.5
                light(key,x*width+52*s*sin(t+j),y*height+41*s*cos(t*1.3+3*j),5*s,0xffdf77,0.67+0.31*sin(j+t*2.5))
                nodes[key]?.isHidden = false
            }
        }
        if snow {
            let a = t.truncatingRemainder(dividingBy:38)
            let pos = (a-27)/10*(width+150*s)-80*s
            let end = max(0,min(width,pos))
            let depth = 9*s*min(1,a/23)
            disc("bank",end+(width-end)/2,height,width-end,2*depth,0xe3f5ff,0.91)
            let plow = put("truck",pos,height-20*s,70*s,36*s)
            disc("hood",35*s,18*s,51*s,19*s,0xffbc23,parent:plow)
            put("cab",29*s,8*s,22*s,17*s,parent:plow).backgroundColor = color(0xffce4d)
            put("window",32*s,7*s,12*s,11*s,parent:plow).backgroundColor = color(0x242e51)
            put("blade",64*s,28*s,6*s,21*s,nil,-0.33,parent:plow).backgroundColor = color(0xff8b25)
            for i in 0...1 {disc("wheel\(i)",(21+27*Double(i))*s,29*s,15*s,15*s,0x17234a,parent:plow)}
        }
    }
}
