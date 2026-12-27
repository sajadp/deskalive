import AppKit
import QuartzCore

struct PetSettings: Codable, Equatable {
    var enabled = false
    var species = 0
    var percent = 100
    var effects = true
    var typing = true

    static let key = "cursorCompanion.v1"
    static func read(from defaults: UserDefaults) -> Self {
        guard let data = defaults.data(forKey: key),
              let p = try? JSONDecoder().decode(Self.self, from: data),
              (0...6).contains(p.species), (65...145).contains(p.percent)
        else { return Self() }
        return p
    }
    var unit: CGFloat { CGFloat(percent) * 0.01 }
}

extension Budget {
    // One pet across all displays. Only animate while something changes.
    var petRate: Int {
        if paused || critical || !visible { return 0 }
        if idle { return eco || battery || lowPower || warm || reducedMotion ? 3 : 4 }
        if warm || reducedMotion { return 20 }
        if eco || battery || lowPower { return 30 }
        return 60
    }
}

final class CompanionActor {
    private let handle: OpaquePointer
    init?() {
        guard let h = DAActorCreate() else { return nil }
        handle = h
    }
    deinit { DAActorDestroy(handle) }
    func advance(_ cursor: CGPoint, _ area: CGRect, _ seconds: TimeInterval,
                 unit: CGFloat, buttons: Int32 = 0, scroll: Int32 = 0,
                 typing: Bool = false, reduced: Bool = false, menu: CGRect = .zero, bird: Bool = false) -> DAPose {
        DAAdvance(handle,cursor,area,menu,Float(unit),Float(seconds),buttons,scroll,typing,reduced,bird)
    }
    func image(_ species: Int, _ scale: CGFloat, effects: Bool, bones: Bool = false) -> CGImage? {
        DAImage(handle,Int32(species),Float(min(3.4,max(0.4,scale))),effects,bones)
    }
}

// Input is in AppKit global points (Y up). All motion and hit geometry uses
// the selected display's usable area in points (Y down), never Retina pixels.
enum PetGeometry {
    static func local(_ cursor: CGPoint, _ area: CGRect) -> CGPoint {
        CGPoint(x:cursor.x-area.minX,y:area.maxY-cursor.y)
    }
    static func origin(_ pose: DAPose, _ area: CGRect, _ side: CGFloat, _ backing: CGFloat) -> CGPoint {
        let x = area.minX + CGFloat(pose.x) - side/2
        let y = area.maxY - CGFloat(pose.y) - side/2
        return CGPoint(x:(x*backing).rounded()/backing,y:(y*backing).rounded()/backing)
    }
    static func menuRect(_ screenRect: CGRect, _ primaryTop: CGFloat, _ area: CGRect) -> CGRect {
        screenRect.offsetBy(dx:-area.minX,dy:area.maxY-primaryTop)
    }
}

// Only timestamp differences, no keyboard listener, key codes, focus data or text.
struct TypingPulse {
    private var lastKey = -10.0
    private var lastPointer = -10.0
    private var until = -10.0
    mutating func update(now: Double, age: Double, mouse: Bool) -> Bool {
        if mouse { lastPointer = now; until = now; lastKey = -10 }
        let stamp = now-age
        if age > 0 && age < 0.35 && stamp > lastPointer + 0.05 && stamp > lastKey + 0.018 {
            if stamp-lastKey < 0.78 { until = stamp + 1.65 }
            lastKey = stamp
        }
        return now < until
    }
}

struct PetInput {
    var presses: Int32 = 0
    private var wheel: Int32 = 0
    private var fraction = 0.0
    private var lastScroll = -10.0
    mutating func scroll(_ delta: Double, precise: Bool, at now: Double) {
        guard delta.isFinite && delta != 0 else { return }
        if now-lastScroll > 0.16 || delta*fraction < 0 { fraction = 0 }
        lastScroll = now
        if Double(wheel)*delta < 0 { wheel = 0 }
        let steps: Double
        if precise {
            fraction += delta
            steps = (fraction/9).rounded(.towardZero)
            fraction -= steps*9
        } else {
            steps = delta > 0 ? ceil(delta) : floor(delta)
        }
        wheel = min(4,max(-4,wheel + Int32(max(-4,min(4,steps)))))
    }
    mutating func accept(_ e: NSEvent) {
        switch e.type {
        case .leftMouseDown: presses |= e.modifierFlags.contains(.control) ? 2 : 1
        case .rightMouseDown: presses |= 2
        case .otherMouseDown: if e.buttonNumber == 2 { presses |= 4 }
        case .scrollWheel:
            // A trackpad can send a whole inertial tail after the fingers lift.
            if e.momentumPhase.isEmpty {
                scroll(Double(e.scrollingDeltaY),precise:e.hasPreciseScrollingDeltas,at:e.timestamp)
            }
        default: break
        }
    }
    mutating func take(_ held: Int32) -> (Int32,Int32) {
        defer { presses = 0; wheel = 0 }
        return (held | presses,wheel)
    }
}

// Keep position tracking at the input cadence. A walking cycle can hold each
// drawing for two ticks, while a paw strike, grab or tumble needs every pose.
struct PetPaintClock {
    private var deadline = 0.0
    private var previousRate = 0
    mutating func due(_ now: Double, rate: Int, force: Bool = false) -> Bool {
        guard rate > 0 else { return false }
        if !force && previousRate == rate && now + 0.002 < deadline { return false }
        let step = 1/Double(rate)
        if force || rate != previousRate || now-deadline > step*0.5 {
            deadline = now+step
        } else {
            deadline += step
        }
        previousRate = rate
        return true
    }
}

final class CompanionPanel: NSPanel {
    let sprite = CALayer()
    private(set) var relocations = 0
    private(set) var drawings = 0
    private var clock = PetPaintClock()
    init() {
        super.init(contentRect:NSRect(x:0,y:0,width:148,height:148),
                   styleMask:[.borderless,.nonactivatingPanel],backing:.buffered,defer:false)
        isReleasedWhenClosed = false
        isOpaque = false
        backgroundColor = .clear
        hasShadow = false
        hidesOnDeactivate = false
        ignoresMouseEvents = true
        isExcludedFromWindowsMenu = true
        animationBehavior = .none
        level = NSWindow.Level(rawValue:Int(CGWindowLevelForKey(.popUpMenuWindow))+1)
        collectionBehavior = [.canJoinAllSpaces,.stationary,.ignoresCycle,.fullScreenNone]
        let surface = NSView(frame:frame)
        surface.layer = CALayer()
        surface.wantsLayer = true
        surface.layer?.addSublayer(sprite)
        contentView = surface
    }
    override var canBecomeKey: Bool { false }
    override var canBecomeMain: Bool { false }
    override func constrainFrameRect(_ frameRect: NSRect, to screen: NSScreen?) -> NSRect { frameRect }
    func present(_ actor: CompanionActor, _ pose: DAPose, _ area: CGRect, _ backing: CGFloat,
                 _ settings: PetSettings, _ plan: Budget, at now: Double, moving: Bool, force: Bool) {
        guard plan.petRate > 0 else { return }
        let unit = settings.unit, side = ceil(148*unit)
        let contact = abs(pose.hit) > 0.001 || pose.curl > 0.001 || pose.grip > 0.001
        var idle = plan
        idle.idle = true
        let activeRate = contact ? plan.petRate : (plan.petRate == 60 ? 30 : min(15,plan.petRate))
        let rate = moving ? activeRate : (pose.sleeping ? 2 : idle.petRate)
        let paint = clock.due(now,rate:rate,force:force || !isVisible || sprite.contentsScale != backing)
        if !paint && !moving { return }
        var image: CGImage?
        if paint {
            let density = min(backing,plan.petRate == 60 ? 2 : 1.5)
            image = actor.image(settings.species,density*unit,effects:settings.effects)
            guard image != nil else { return }
            drawings += 1
        }
        show(image,at:PetGeometry.origin(pose,area,side,backing),side:side,scale:backing)
    }
    func show(_ image: CGImage?, at origin: CGPoint, side: CGFloat, scale: CGFloat) {
        CATransaction.begin()
        CATransaction.setDisableActions(true)
        // Slide a single layer inside a small transparent margin. The window
        // server only needs a new origin when the sprite leaves that margin.
        let target = CGRect(origin:origin,size:CGSize(width:side,height:side))
        let viewport = target.insetBy(dx:-80,dy:-54)
        if frame.size != viewport.size || !frame.contains(target) {
            relocations += 1
            setFrame(viewport,display:false)
        }
        let local = target.offsetBy(dx:-frame.minX,dy:-frame.minY)
        if local != sprite.frame { sprite.frame = local }
        if sprite.contentsScale != scale { sprite.contentsScale = scale }
        if let image = image { sprite.contents = image }
        CATransaction.commit()
        if !isVisible { orderFrontRegardless() }
    }
}

final class CompanionDriver {
    private var settings = PetSettings()
    private var plan = Budget()
    private var actor: CompanionActor?
    private var panel: CompanionPanel?
    private var timer: Timer?
    private var local: Any?, global: Any?, activation: NSObjectProtocol?
    private var input = PetInput()
    private var rhythm = TypingPulse()
    private var previous: CGPoint?
    private var last: Double = 0
    private var redraw = true
    private var menu = CGRect.zero, menuUntil = 0.0, probeAt = 0.0
    private var previousArea = CGRect.zero
    private var rate = 0
    private var needsOrder = true
    private var busy = false
    var active: Bool { timer != nil }

    func apply(_ value: PetSettings, budget: Budget) {
        let changed = value != settings
        let reset = settings.species != value.species || plan.reducedMotion != budget.reducedMotion
        settings = value
        plan = budget
        guard settings.enabled && budget.petRate > 0 else { stop(); return }
        if reset { actor = nil; rhythm = TypingPulse() }
        if changed || reset { redraw = true }
        if timer == nil {
            if panel == nil { panel = CompanionPanel() }
            listen()
            schedule(budget.petRate)
        }
    }
    private func listen() {
        let mask: NSEvent.EventTypeMask = [.leftMouseDown,.rightMouseDown,.otherMouseDown,.scrollWheel]
        local = NSEvent.addLocalMonitorForEvents(matching:mask) { [weak self] e in
            self?.receive(e)
            return e
        }
        global = NSEvent.addGlobalMonitorForEvents(matching:mask) { [weak self] e in
            self?.receive(e)
        }
        activation = NSWorkspace.shared.notificationCenter.addObserver(
            forName:NSWorkspace.didActivateApplicationNotification,object:nil,queue:.main
        ) { [weak self] _ in
            guard let self = self, self.active else { return }
            self.needsOrder = true
            self.redraw = true
        }
    }
    private func receive(_ e: NSEvent) {
        input.accept(e)
        if input.presses != 0 { redraw = true }
        if input.presses & 2 != 0 {
            menuUntil = ProcessInfo.processInfo.systemUptime+0.9
            probeAt = 0
            needsOrder = true
        }
        if rate < plan.petRate { schedule(plan.petRate) }
    }
    private func schedule(_ fps: Int) {
        guard fps > 0, fps != rate else { return }
        timer?.invalidate()
        rate = fps
        let t = Timer(timeInterval:1/Double(fps),repeats:true) { [weak self] _ in self?.tick() }
        t.tolerance = 0.06/Double(fps)
        RunLoop.main.add(t,forMode:.common)
        timer = t
    }
    func stop() {
        guard timer != nil || panel != nil else { return }
        timer?.invalidate();timer = nil;rate = 0
        if let m = global { NSEvent.removeMonitor(m);global = nil }
        if let m = local { NSEvent.removeMonitor(m);local = nil }
        if let a = activation { NSWorkspace.shared.notificationCenter.removeObserver(a);activation = nil }
        actor = nil;previous = nil;last = 0;redraw = true
        menuUntil = 0;menu = .zero;input = PetInput();rhythm = TypingPulse()
        previousArea = .zero
        let old = panel;panel = nil
        old?.orderOut(nil);old?.close()
    }
    deinit { stop() }

    // Only while a secondary-click menu is expected. Read level and bounds
    // of on-screen windows, never titles, owners, or screen content.
    private func updateMenu(_ now: Double, _ point: CGPoint, _ area: CGRect, _ primaryTop: CGFloat) {
        guard (now < menuUntil || !menu.isEmpty) && now >= probeAt else { return }
        probeAt = now + (menu.isEmpty ? 0.075 : 0.15)
        menu = .zero
        guard let list = CGWindowListCopyWindowInfo([.optionOnScreenOnly,.excludeDesktopElements],
                                                     kCGNullWindowID) as? [[String:Any]] else { return }
        for item in list.prefix(64) {
            guard let level = item[kCGWindowLayer as String] as? Int,
                  level == Int(CGWindowLevelForKey(.popUpMenuWindow)),
                  let dict = item[kCGWindowBounds as String] as? [String:Any],
                  let box = CGRect(dictionaryRepresentation:dict as CFDictionary) else { continue }
            let candidate = PetGeometry.menuRect(box,primaryTop,area)
            if candidate.insetBy(dx:-28,dy:-28).contains(point) { menu = candidate;return }
        }
    }
    private func tick() {
        guard !busy,let panel = panel,plan.petRate > 0 else { return }
        busy = true
        defer { busy = false }
        let pos = NSEvent.mouseLocation
        let screens = NSScreen.screens
        guard let display = screens.first(where:{ Monitor.local(pos,$0.frame) != nil }) else {
            if panel.isVisible { panel.orderOut(nil) }
            actor = nil;return
        }
        let area = display.visibleFrame
        guard area.width >= 100,area.height >= 100 else { panel.orderOut(nil);return }
        if area != previousArea {
            actor = nil;previousArea = area;menu = .zero;menuUntil = 0
            redraw = true;last = 0;previous = nil;rhythm = TypingPulse()
        }
        let now = ProcessInfo.processInfo.systemUptime
        let point = PetGeometry.local(pos,area)
        let dt = last == 0 ? 1/60.0 : now-last
        last = now
        var held = Int32(NSEvent.pressedMouseButtons & 7)
        if held == 1 && NSEvent.modifierFlags.contains(.control) { held = 2 }
        let (buttons,wheel) = input.take(held)
        let moved = previous != pos || buttons != 0 || wheel != 0
        previous = pos
        let typing = settings.typing && rhythm.update(now:now,age:CGEventSource.secondsSinceLastEventType(
            .combinedSessionState,eventType:.keyDown),mouse:moved)
        updateMenu(now,point,area,screens.first?.frame.maxY ?? 0)
        if actor == nil { actor = CompanionActor() }
        guard let actor = actor else { return }
        let unit = settings.unit
        let pose = actor.advance(point,CGRect(origin:.zero,size:area.size),dt,unit:unit,buttons:buttons,
                                 scroll:wheel,typing:typing,reduced:plan.reducedMotion,menu:menu,
                                 bird:settings.species == 4 || settings.species == 5)
        let moving = moved || pose.active || !menu.isEmpty
        // Sample cheaply for motion when idle. Rendering has its own slower clock.
        schedule(moving ? plan.petRate : min(20,plan.petRate))
        panel.present(actor,pose,area,display.backingScaleFactor,settings,plan,at:now,moving:moving,force:redraw)
        redraw = false
        if needsOrder { panel.orderFrontRegardless();needsOrder = false }
    }
}
