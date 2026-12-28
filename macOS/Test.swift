import AppKit
import QuartzCore
import UniformTypeIdentifiers

private func check(_ pass: Bool,_ desc: String) {
    if !pass { print("FAIL \(desc)");exit(1) }
    print("PASS \(desc)")
}
private func screenshot(_ world:Canvas,_ dest:URL) -> Data {
    let width = Int(world.layer.bounds.width), height = Int(world.layer.bounds.height)
    let ctx = CGContext(data:nil,width:width,height:height,bitsPerComponent:8,bytesPerRow:4*width,
                        space:CGColorSpaceCreateDeviceRGB(),bitmapInfo:CGImageAlphaInfo.premultipliedLast.rawValue)!
    ctx.translateBy(x:0,y:Double(height));ctx.scaleBy(x:1,y:-1)
    world.layer.render(in:ctx)
    let data = Data(bytes:ctx.data!,count:4*width*height)
    let image = ctx.makeImage()!
    let png = CGImageDestinationCreateWithURL(dest as CFURL,UTType.png.identifier as CFString,1,nil)!
    CGImageDestinationAddImage(png,image,nil)
    let samples = stride(from:0,to:data.count,by:113).map { data[$0] }
    check(CGImageDestinationFinalize(png) && Set(samples).count > 10,"image \(dest.lastPathComponent)")
    return data
}
// Run from the AppKit smoke test without injecting system input.
func checkPalDrag() {
    let size = CGSize(width:960,height:540)
    var saved = Profile(scene:25)
    for id in World.pals {
        let v = Surface(frame:CGRect(origin:.zero,size:size))
        v.profile.scene = id
        v.world.motion.time = 3.2
        v.world.pal.update(v.profile,size,3.2,0.04)
        let grip = v.world.pal.grip
        let p = CGPoint(x:grip.midX-8,y:grip.midY+9)
        let target = CGPoint(x:p.x+108,y:p.y-20)
        var commits = 0
        v.place = { kind,at in
            commits += 1
            saved.setHome(for:kind,at:at)
        }
        v.setFrameRate(8)
        v.begin(p)
        v.move(target)
        v.setFrameRate(30)
        v.setFrameRate(12)
        v.finish()
        v.stop()
        check(commits == (id == 13 ? 0 : 1),"retimed drag or pinned bear \(id)")
        if id == 17 {
            check(v.world.pal.spill == nil,"drag should not splash")
            v.begin(p)
            v.finish()
            check(v.world.pal.spill != nil && commits == 1,"cat tap splashes without a placement")
        }
        if id == 13 {continue}
        var loaded = try! JSONDecoder().decode(Profile.self,from:JSONEncoder().encode(saved))
        check(loaded.scene == 25 && loaded.safe,"scheduled scene unchanged \(id)")
        loaded.scene = id
        v.world.pal.update(loaded,size,3.24,0.04)
        let dx = v.world.pal.grip.midX-grip.midX
        let dy = v.world.pal.grip.midY-grip.midY
        check(abs(dx-108)<0.1 && abs(dy+20)<0.1,"no jump after mid-step drop \(id)")
        let q = CGPoint(x:v.world.pal.grip.midX,y:v.world.pal.grip.midY)
        v.setFrameRate(12);v.begin(q);v.move(p);v.setFrameRate(0);v.finish()
        check(commits == 1 && v.world.pal.held == nil,"pause cancels pending drag \(id)")
    }
    check(saved.positions?.count == 3,"independent saved placements")
}
func runTests() {
    testWeeklyReport()
    for (index,hz) in [70.0,800.0,7800.0].enumerated() {
        let meter=BandMeter()
        let samples=(0..<4096).map { Float(sin(2*Double.pi*hz*Double($0)/48000)*0.07) }
        samples.withUnsafeBufferPointer{meter.feed($0.baseAddress!,$0.count,1,48000,1)}
        let s=meter.read(1)
        check([s.low,s.mid,s.high][index]==s.peak && s.peak>0.5 && meter.read(2).peak<0.001,"three-band response and silence")
    }
    let lights=Canvas(),size=CGSize(width:870,height:512)
    lights.reactive=true
    lights.draw(size,Profile(scene:25),nil,0.033,eco:false)
    let dim=lights.nodes["light2"]!.opacity
    lights.sound=Spectrum(low:1,mid:0,high:0)
    lights.draw(size,Profile(scene:25),nil,0.033,eco:false)
    check(lights.nodes["light2"]!.opacity>dim+0.45 && lights.nodes["light2"]!.opacity>lights.nodes["light0"]!.opacity,"bass raises central curtain")
    for x in [80.0,550.0] {
        let kitten=DAKittenCreate()!
        var track=KittenPath()
        var steps=0,air=0,sleep=0,play=0
        for i in 0..<1740 {
            let p=track.advance(width:1100,ledge:CGRect(x:x,y:-360,width:420,height:340),mouse:.zero,seconds:1/30)
            if p.wall>0.9 {steps+=1}
            if p.air>0.6 {air+=1}
            if p.sleep>0.9 {sleep+=1}
            if p.game>0.5 {play+=1}
            do {
                if !track.x.isFinite || !track.y.isFinite || track.x<0 || track.x>1100 || track.y>1 {fatalError("kitten outside work area")}
            }
            if i%6==0 && DAKittenFrame(kitten,p,0.033,208)==nil {fatalError("kitten image")}
        }
        DAKittenDestroy(kitten)
        check(steps>80 && air>8 && sleep>30 && play>30,"kitten jumps, climbs, plays and rests")
    }
    let folder = URL(fileURLWithPath:FileManager.default.currentDirectoryPath).appendingPathComponent("Evidence")
    try! FileManager.default.createDirectory(at:folder,withIntermediateDirectories:true)
    checkPets(folder)
    check(World.library.count == 11,"11 gallery entries")
    for n in [1,2,3,4,8] {
        var b = Budget(); b.screens = n
        check(b.fps*n <= 60,"display budget \(n)")
        b.battery = true; check(b.fps <= 12,"battery")
        b.idle = true; check(b.fps <= 3,"idle")
        b.visible = false;check(b.fps == 0,"occlusion")
        b.visible = true;b.critical = true;check(b.fps == 0,"critical")
        b.critical = false;b.paused = true;check(b.fps == 0,"pause")
    }
    let r = CGRect(x:-1920,y:0,width:1920,height:1080)
    check(Monitor.local(CGPoint(x:-960,y:540),r) == CGPoint(x:0.5,y:0.5),"left of primary")
    check(Monitor.local(.zero,r) == nil,"seam")
    let points = FinderLayout.parse("-960,540\n-960,540\n0,0\nbad",primaryTop:1080,screen:r)
    check(points == [CGPoint(x:0.5,y:0.5)],"Finder geometry and duplicate removal")
    check(Monitor.local(CGPoint(x:480,y:1320),CGRect(x:0,y:1080,width:960,height:960)) == CGPoint(x:0.5,y:0.75),"above primary")
    var p = Profile()
    p.schedule = true
    check(p.at(6)==25 && p.at(7)==9 && p.at(19)==25,"schedule")
    p.sunrise = 19;p.sunset = 6
    check(p.at(23)==9 && p.at(11)==25,"overnight")
    let json = try! JSONEncoder().encode(p)
    let copy = try! JSONDecoder().decode(Profile.self,from:json)
    check(copy == p && copy.safe,"local preset")
    p.scene = -42;check(!p.safe,"invalid theme")
    p = Profile();p.zoom = 999; check(!p.safe,"invalid zoom")
    for id in [10,13,14,15,17,20] {
        let pack = Poses(id)!
        check(pack.frame(0)?.width == 960 && pack.frame(pack.offsets.count) == nil,"pose bounds \(id)")
        if !World.pals.contains(id) {check(pack.frame(589)?.height == 416,"pose crop")}
    }
    var motion = Motion()
    motion.toss(1.3)
    for _ in 0..<900 {
        motion.advance(1/30,CGPoint(x:0.1,y:0.1),23)
        if motion.ball < 0 || motion.ball > 1 || motion.high < 0 {fatalError("ball")}
    }
    check(motion.nap>0.9 && motion.smile>0.9,"sleep, smile and ball bounds")
    for kind in World.pals {
        var profile = Profile()
        profile.scene = kind
        var state = PalState()
        let size=CGSize(width:960,height:540)
        state.update(profile,size,0,0.03)
        check(kind == 13 ? state.home.x > 760 : state.home.x == 480,"initial placement \(kind)")
        profile.home = CGPoint(x:0.09,y:0.91)
        state.update(profile,size,1,0.03)
        check(profile.safe && (kind == 13 ? state.home.x > 760 : state.home.x < 180),"per-display landing \(kind)")
    }
    for hz in [3,8,30] {
        var winter = Snowfall(), cleared = false
        let step = 1.0/Double(hz)
        for i in 0..<(hz*92) {
            winter.advance(step,0.8,i>hz*20 ? -1 : 1,960)
            if winter.moving && winter.truck<0.44 && winter.banks[32]<3 {cleared = true}
        }
        check(winter.passes>=2 && cleared && winter.wind < -0.98,"idle snowfall, wind and repeated automatic plowing")
    }
    let canvas = Canvas()
    let cold = Profile(scene:22)
    for _ in 0..<156 {canvas.draw(CGSize(width:960,height:540),cold,nil,0.1,eco:false)}
    check(canvas.nodes["plow"]?.isHidden == false && canvas.nodes["plow"]?.contents != nil,"visible plow in mid-pass")
    _ = screenshot(canvas,folder.appendingPathComponent("snowplow.png"))
    canvas.clear()
    for id in World.library.map({$0.id})+[14,15,17,20] {
        autoreleasepool {
            let p = Profile(scene:id)
            check(Images.get("tile\(id).jpg") != nil,"thumbnail \(id)")
            let size = CGSize(width:960,height:540)
            for _ in 0..<10 {canvas.draw(size,p,CGPoint(x:0.28,y:0.42),0.05,eco:false)}
            let a = screenshot(canvas,folder.appendingPathComponent("\(id)-a.png"))
            for frame in 0..<36 {
                canvas.draw(size,p,CGPoint(x:0.80,y:0.78),1/30,eco:frame>30)
            }
            let b = screenshot(canvas,folder.appendingPathComponent("\(id)-b.png"))
            check(a != b,"scene changes \(id)")
            if id == 17 {
                let t = canvas.motion.time
                canvas.pal.tap(id,t)
                let spill = canvas.pal.spill!
                check(CoffeeSpill.vx.count == 9 && CoffeeSpill.vy.count == 9,"nine drops")
                for i in CoffeeSpill.vx.indices {
                    let rise = spill.sample(i,0.17)!, crest = spill.sample(i,0.51)!
                    check(rise.point.y < spill.start.y && crest.r > 0 && spill.sample(i,1.5) == nil,"drop path")
                }
                canvas.pal.tap(id,t+0.1)
                check(canvas.pal.hit == t,"coffee cooldown")
                for _ in 0..<6 {canvas.draw(size,p,nil,1/30,eco:false)}
                check(canvas.nodes["coffeeRain"]?.isHidden == false && canvas.nodes["drop8"]?.isHidden == false,"visible drops")
                _ = screenshot(canvas,folder.appendingPathComponent("coffee-spill.png"))
                let n = canvas.nodes.count
                for _ in 0..<50 {canvas.draw(size,p,nil,1/30,eco:false)}
                check(canvas.pal.spill == nil && canvas.nodes["coffeeRain"]?.isHidden == true,"coffee settles")
                let again = canvas.motion.time
                canvas.pal.tap(id,again)
                canvas.draw(size,p,nil,1/30,eco:false)
                check(canvas.pal.hit == again && canvas.nodes.count == n,"reuse splash layers")
            }
            check(canvas.nodes.count < 120,"bounded layer count \(id)")
            for sz in [CGSize(width:384,height:768),CGSize(width:1024,height:360),CGSize(width:512,height:512)] {
                canvas.draw(sz,p,nil,5,eco:true)
                check(canvas.layer.bounds.size == sz,"layout \(sz)")
            }
        }
    }
    canvas.icons = [CGPoint(x:0.2,y:0.37),CGPoint(x:0.8,y:0.53)]
    for kind in [0,9,16] {
        canvas.draw(CGSize(width:960,height:540),Profile(scene:kind),nil,0.1,eco:true)
        check(canvas.nodes["isle1"]?.contents != nil,"sample icon layout")
        _ = screenshot(canvas,folder.appendingPathComponent("aligned-\(kind).png"))
    }
    canvas.icons = nil
    canvas.draw(CGSize(width:960,height:540),Profile(scene:11),nil,0.1,eco:true,background:art.appendingPathComponent("world22.jpg"))
    check(canvas.nodes["glass0"]?.contents != nil,"custom photo panels")
    _ = screenshot(canvas,folder.appendingPathComponent("photo.png"))
    canvas.clear()
    check(canvas.nodes.isEmpty,"released layers")
    print("PASS offline macOS renderer. No physical display or battery measurement.")
}
