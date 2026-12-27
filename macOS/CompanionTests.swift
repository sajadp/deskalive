import AppKit
import SwiftUI
import Darwin

// Test inputs never leave the actor. No mouse or keyboard events are posted.
func checkPets(_ folder: URL) {
    var paint = PetPaintClock()
    let walking = (0..<120).filter { paint.due(Double($0)/60,rate:30) }.count
    precondition(walking == 60)
    precondition(paint.due(2,rate:4) && !paint.due(2.05,rate:4))
    precondition(paint.due(2.06,rate:4,force:true) && paint.due(2.07,rate:60))
    precondition(!paint.due(2.08,rate:0,force:true))
    print("PASS independent motion and drawing rates, immediate contact, idle and pause")
    var budget = Budget()
    precondition(budget.petRate == 60)
    budget.battery = true;precondition(budget.petRate == 30)
    budget.idle = true;precondition(budget.petRate == 3)
    budget.critical = true;precondition(budget.petRate == 0)
    budget = Budget();budget.paused = true;precondition(budget.petRate == 0)
    budget.paused = false;budget.visible = false;precondition(budget.petRate == 0)
    let suite = "DeskAlive.Cursor.Test."+UUID().uuidString
    let prefs = UserDefaults(suiteName:suite)!
    defer { prefs.removePersistentDomain(forName:suite) }
    precondition(!PetSettings.read(from:prefs).enabled)
    var config = PetSettings(enabled:true,species:6,percent:145)
    prefs.set(try! JSONEncoder().encode(config),forKey:PetSettings.key)
    precondition(PetSettings.read(from:prefs) == config)
    config.species = 7
    prefs.set(try! JSONEncoder().encode(config),forKey:PetSettings.key)
    precondition(!PetSettings.read(from:prefs).enabled)
    let monitor = CGRect(x:-1920,y:1080,width:1920,height:1056)
    precondition(PetGeometry.local(CGPoint(x:-1880,y:2040),monitor) == CGPoint(x:40,y:96))
    precondition(PetGeometry.menuRect(CGRect(x:-1800,y:-1000,width:100,height:250),1080,monitor).origin == CGPoint(x:120,y:56))
    var input = PetInput()
    input.scroll(3,precise:true,at:1);precondition(input.take(0).1 == 0)
    input.scroll(7,precise:true,at:1.04);precondition(input.take(0).1 == 1)
    input.scroll(5,precise:false,at:1.06);input.scroll(-1,precise:false,at:1.07)
    precondition(input.take(0).1 == -1)
    var pulse = TypingPulse()
    precondition(!pulse.update(now:1,age:0.01,mouse:false))
    precondition(!pulse.update(now:1.1,age:0.11,mouse:false))
    precondition(pulse.update(now:1.2,age:0.01,mouse:false))
    precondition(!pulse.update(now:1.3,age:0.11,mouse:true))
    print("PASS pet preferences, budgets, typing pulse, trackpad and display coordinates")

    let area = CGRect(x:0,y:0,width:1280,height:768)
    let p = CGPoint(x:540,y:410)
    for hz in [30,60,120] {
        let actor = CompanionActor()!
        let step = 1/Double(hz)
        func tick(_ button: Int32 = 0,_ scroll: Int32 = 0,_ typing: Bool = false) -> DAPose {
            actor.advance(p,area,step,unit:1,buttons:button,scroll:scroll,typing:typing)
        }
        var pose = tick()
        for _ in 0..<hz { pose = tick(2) }
        precondition(pose.hit < -0.95 && pose.grip == 0)
        _ = tick()
        for j in 0..<hz {
            pose = actor.advance(CGPoint(x:540+j*300/hz,y:410),area,step,unit:1,buttons:1)
        }
        precondition(pose.grip > 0.96 && pose.x > 770)
        for _ in 0..<hz { pose = tick() }
        precondition(pose.grip < 0.01 && pose.hit == 0)
        for j in 0..<hz { pose = tick(0,j % (hz/10) == 0 ? 1 : 0) }
        precondition(pose.curl>0.95)
        for _ in 0..<hz { pose = tick() }
        precondition(pose.curl == 0)
        for _ in 0..<hz*2 { pose = tick(0,0,true) }
        precondition(pose.keyboard>0.98 && pose.x > 1190)
        for _ in 0..<hz {pose = tick()}
        precondition(pose.keyboard==0)
        for _ in 0..<hz {pose = actor.advance(p,area,step,unit:1,scroll:1,reduced:true)}
        precondition(pose.curl == 0)
    }
    print("PASS pet click, drag, scroll, typing, return and Reduce Motion at 30/60/120 Hz")

    // Exercise the Swift-to-C++ bridge and the two optional overlays.
    for circle in [false,true] {
        let demo = CompanionActor()!
        for i in 0..<90 {
            let a = Double(min(i,45)) * 9.15 / 60
            let q = CGPoint(x:540 + 90*cos(a), y:410 + 90*sin(a))
            let tap = !circle && (i == 45 || i == 55)
            _ = demo.advance(circle ? q : p,area,1/60.0,unit:1,buttons:tap ? 1 : 0,bird:true)
        }
        let plain = demo.image(5,2,effects:false)!.dataProvider!.data!
        let fx = demo.image(5,2,effects:true)!.dataProvider!.data!
        precondition(!CFEqual(plain,fx),"missing stars or hearts")
    }
    let n = 200
    let sheet = CGContext(data:nil,width:7*n,height:7*n,bitsPerComponent:8,bytesPerRow:0,
              space:CGColorSpaceCreateDeviceRGB(),bitmapInfo:CGImageAlphaInfo.premultipliedLast.rawValue)!
    sheet.setFillColor(red:0.16,green:0.14,blue:0.25,alpha:1)
    sheet.fill(CGRect(x:0,y:0,width:7*n,height:7*n))
    var frames = 0
    for species in 0..<7 {
        let actor = CompanionActor()!
        let shots = [8,17,28,63,94,105,187]
        for j in 0..<195 {
            let press: Int32 = j == 12 || (41..<76).contains(j) ? 1 : 0
            let pos = CGPoint(x:540+max(0,min(j-41,34))*7,y:410)
            _ = actor.advance(j>=76 ? p : pos,area,1/60.0,unit:1,buttons:press,
                              scroll:j==84 ? 1 : 0,typing:j>=124,bird:species == 4 || species == 5)
            guard let image = actor.image(species,2,effects:true,bones:false) else {fatalError("CG pet image")}
            precondition(image.width==296 && image.height==296)
            if let col = shots.firstIndex(of:j) {
                let data = image.dataProvider!.data!
                let pixels = CFDataGetBytePtr(data)!
                var opaque = 0
                for y in 0..<296 {
                    for x in 0..<296 {
                        let alpha = pixels[y*image.bytesPerRow+x*4+3]
                        if alpha > 100 { opaque += 1 }
                        if y==0 || x==0 || x==295 || y==295 { precondition(alpha==0,"pet clipped") }
                    }
                }
                precondition(opaque>1000,"empty pet")
                sheet.draw(image,in:CGRect(x:col*n-45,y:(6-species)*n-45,width:290,height:290))
            }
            frames += 1
        }
        precondition(actor.image(-1,1,effects:false)==nil)
        precondition(actor.image(7,1,effects:false)==nil)
        precondition(actor.image(species,0.65,effects:false,bones:true)!.width == 97)
        precondition(actor.image(species,2.9,effects:true)!.width == 430)
    }
    let png = NSBitmapImageRep(cgImage:sheet.makeImage()!).representation(using:.png,properties:[:])!
    try! png.write(to:folder.appendingPathComponent("Companions.png"))
    print("PASS \(frames) CG pet frames, 49 visible and unclipped poses, both scale limits")
}

func checkPetPanel(_ screen: NSScreen) {
    let win = CompanionPanel()
    let actor = CompanionActor()!
    let size = CGRect(x:0,y:0,width:800,height:640)
    _ = actor.advance(CGPoint(x:400,y:310),size,0.016,unit:1)
    let key = NSApp.keyWindow
    let image = actor.image(0,2,effects:false)!
    let origin = CGPoint(x:screen.frame.midX,y:screen.frame.midY)
    win.show(image,at:origin,side:148,scale:screen.backingScaleFactor)
    for dx in [-55,41,0,62,70] {
        let p = CGPoint(x:origin.x+CGFloat(dx),y:origin.y)
        win.show(image,at:p,side:148,scale:screen.backingScaleFactor)
        precondition(abs(win.sprite.frame.minX+win.frame.minX-p.x)<1)
    }
    precondition(win.relocations==1)
    precondition(win.isVisible && win.ignoresMouseEvents && !win.canBecomeKey && !win.canBecomeMain)
    precondition(win.level.rawValue>NSWindow.Level.popUpMenu.rawValue && key == NSApp.keyWindow)
    win.close()
    let driver = CompanionDriver()
    let enabled = PetSettings(enabled:true)
    driver.apply(enabled,budget:Budget())
    precondition(driver.active)
    var budget = Budget()
    budget.critical = true
    driver.apply(enabled,budget:budget)
    precondition(!driver.active)
    driver.apply(enabled,budget:Budget())
    driver.apply(PetSettings(),budget:Budget())
    precondition(!driver.active)
    print("PASS nonactivating transparent companion panel, popup level and teardown")
}

// Open the real sheet through the same published binding as the gallery.
// Wait for AppKit to present it before checking the live preview.
func checkPetStudio(_ store: Store, _ host: NSWindow, _ finished: @escaping () -> Void) {
    func stage(_ v: NSView) -> PetStage? {
        if let result = v as? PetStage { return result }
        for child in v.subviews {
            if let result = stage(child) { return result }
        }
        return nil
    }
    func capture(_ fa: Bool, _ retry: Int = 0) {
        store.fa = fa
        DispatchQueue.main.asyncAfter(deadline:.now()+0.85) {
            guard let view = host.attachedSheet?.contentView,
                  let pet = stage(view), pet.renders>1 else {
                if retry < 4 { capture(fa,retry+1);return }
                fatalError("Companion sheet missing or preview is not animating")
            }
            precondition(view.bounds.width<=750 && view.bounds.height<=720 && pet.bounds.height>=210)
            view.layoutSubtreeIfNeeded()
            view.displayIfNeeded()
            let rep = view.bitmapImageRepForCachingDisplay(in:view.bounds)!
            view.cacheDisplay(in:view.bounds,to:rep)
            let name = fa ? "Pets-FA" : "Pets-EN"
            try! rep.representation(using:.png,properties:[:])!.write(to:URL(fileURLWithPath:"Evidence/"+name+".png"))
            print("PASS \(name) visible settings, \(pet.renders) preview frames")
            if !fa { capture(true);return }
            store.editingPet = false
            store.fa = false
            DispatchQueue.main.asyncAfter(deadline:.now()+0.65) { finished() }
        }
    }
    store.editingPet = true
    capture(false)
}
