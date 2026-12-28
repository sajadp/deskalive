import AppKit
import SwiftUI
import ServiceManagement
import IOKit.ps
import UniformTypeIdentifiers

func screenID(_ screen: NSScreen) -> String {
    let number = (screen.deviceDescription[NSDeviceDescriptionKey("NSScreenNumber")] as? NSNumber)?.uint32Value ?? 0
    if let id = CGDisplayCreateUUIDFromDisplayID(number)?.takeRetainedValue() {
        return CFUUIDCreateString(nil,id) as String
    }
    return "display-\(number)"
}

final class Surface: NSView {
    let world = Canvas()
    var profile = Profile()
    var photo: URL?
    var preview = false
    var referenceWidth = 0.0
    private(set) var updates = 0
    var synthetic: Bool?
    var drag: ((CGPoint)->Void)?
    var place: ((Int,CGPoint)->Void)?
    private var start: CGPoint?
    private var from = CGPoint.zero
    private var grab: PalPanel?
    private func local(_ event:NSEvent) -> CGPoint {
        let q = convert(event.locationInWindow,from:nil)
        return CGPoint(x:q.x,y:bounds.height-q.y)
    }
    func cancelPal() {start=nil;world.pal.held=nil;grab?.orderOut(nil);grab=nil}
    func begin(_ p:CGPoint) {
        guard World.pals.contains(profile.scene),world.pal.hitTest(p) else {return}
        // Grab the current pose, including any step away from the resting spot.
        start=p;from=CGPoint(x:world.pal.grip.midX,y:world.pal.grip.midY)
    }
    func move(_ p:CGPoint) {
        guard let a=start,profile.scene != 13,hypot(p.x-a.x,p.y-a.y)>3 || world.pal.held != nil else {return}
        world.pal.held=CGPoint(x:(from.x+p.x-a.x)/max(1,bounds.width),y:(from.y+p.y-a.y)/max(1,bounds.height))
        changed=true
    }
    func finish() {
        guard start != nil else {return}
        start=nil
        if let position=world.pal.held {
            world.pal.held=nil
            world.pal.spill=nil
            world.pal.walkFrom=world.motion.time
            place?(profile.scene,position)
        } else {world.pal.tap(profile.scene,world.motion.time)}
        changed=true
    }
    override func mouseUp(with event:NSEvent) {if preview && start != nil {move(local(event));finish()}}
    var changed = true
    private var tick: Timer?
    private var last = 0.0
    private(set) var rate = 0
    weak var audio:AuroraSound?
    var followSound=false
    private var saving = false
    override init(frame: NSRect) {
        super.init(frame:frame)
        wantsLayer = true
        layer?.addSublayer(world.layer)
    }
    required init?(coder: NSCoder) { fatalError() }
    override func layout() {
        super.layout()
        changed = true
        paint(force:true)
    }
    override func mouseDragged(with event: NSEvent) {
        if preview && start != nil {move(local(event));return}
        if preview && profile.scene == 24 {
            let pt = convert(event.locationInWindow,from:nil)
            drag?(CGPoint(x:min(1,max(0,pt.x/max(1,bounds.width))),
                          y:min(1,max(0,1-pt.y/max(1,bounds.height)))))
        }
    }
    override func mouseDown(with event:NSEvent) {
        if preview {begin(local(event))}
        if preview && profile.scene == 23 { world.motion.toss(0.76) }
    }
    private var mouse: CGPoint? {
        if let moving = synthetic {
            let time = ProcessInfo.processInfo.systemUptime
            return moving ? CGPoint(x:0.5+0.42*cos(time*1.8),y:0.5+0.38*sin(time*3)) : CGPoint(x:0.5,y:0.5)
        }
        guard let win = window else { return nil }
        return Monitor.local(NSEvent.mouseLocation,win.convertToScreen(convert(bounds,to:nil)))
    }
    func setBudget(_ budget: Budget) {
        var plan = budget
        plan.visible = plan.visible && window?.isVisible == true &&
            window?.occlusionState.contains(.visible) == true && !isHiddenOrHasHiddenAncestor
        plan.preview = preview
        plan.idle = world.motion.rest > 2 && !(profile.scene == 25 && followSound)
        saving = plan.eco || plan.battery || plan.lowPower || plan.warm || plan.reducedMotion
        setFrameRate(plan.fps)
        if changed && plan.visible { paint(force:true) }
    }
    func setFrameRate(_ fps: Int) {
        guard fps != rate else {return}
        guard fps > 0 else {stop();return}
        // Retiming the renderer must not release a captured drag.
        tick?.invalidate()
        rate = fps
        let clock = Timer(timeInterval:1/Double(fps),repeats:true) { [weak self] _ in
            self?.paint(force:false)
        }
        clock.tolerance = 0.12/Double(fps)
        RunLoop.main.add(clock,forMode:.common)
        tick = clock
        changed = true
    }
    func paint(force:Bool) {
        guard bounds.width > 1, bounds.height > 1, window != nil else { return }
        let now = ProcessInfo.processInfo.systemUptime
        let dt = last == 0 ? 0.016 : max(0,now-last)
        if !force && window?.occlusionState.contains(.visible) != true { stop(); return }
        last = now
        let cursor = mouse
        if !force && !changed && (profile.scene == 11 || profile.scene == 24)
            && world.motion.rest > 2 && cursor == lastCursor { return }
        lastCursor = cursor
        world.unitForIcons = referenceWidth > 0 ? bounds.width/referenceWidth : 1
        if profile.scene == 25 {
            world.reactive = followSound && (audio?.system == .live || audio?.room == .live)
            world.sound = world.reactive ? (audio?.level ?? Spectrum()) : Spectrum()
        }
        world.draw(bounds.size,profile,cursor,dt,eco:saving,background:photo)
        if !preview && synthetic == nil && place != nil && World.pals.contains(profile.scene) && window?.isVisible == true {
            if grab == nil {grab=PalPanel(self)}
            if start == nil {grab?.sync(world.pal.grip)}
        } else if let handle=grab {handle.orderOut(nil);grab=nil;start=nil}
        updates += 1
        changed = false
    }
    private var lastCursor: CGPoint?
    func stop() {
        grab?.orderOut(nil);grab=nil;start=nil;world.pal.held=nil
        tick?.invalidate();tick = nil;rate = 0;last = 0
    }
    deinit { tick?.invalidate() }
}

final class DesktopWindow: NSWindow {
    let surface = Surface(frame:.zero)
    init(_ screen: NSScreen) {
        super.init(contentRect:screen.frame,styleMask:.borderless,backing:.buffered,defer:false)
        isReleasedWhenClosed = false; hasShadow = false; ignoresMouseEvents = true
        isOpaque = true; backgroundColor = .black
        level = NSWindow.Level(rawValue:Int(CGWindowLevelForKey(.desktopWindow))+1)
        collectionBehavior = [.canJoinAllSpaces,.stationary,.ignoresCycle]
        isExcludedFromWindowsMenu = true
        contentView = surface
        setFrame(screen.frame,display:false)
    }
    override var canBecomeKey: Bool { false }
    override var canBecomeMain: Bool { false }
}

final class Store: ObservableObject {
    @Published var screens = NSScreen.screens
    @Published var target = ""
    @Published var selection = Profile() {
        didSet {
            guard !target.isEmpty, selection.safe else { return }
            profiles[target] = selection
            defaults.set(try? JSONEncoder().encode(profiles),forKey:"profiles")
            apply()
        }
    }
    @Published var running = false
    @Published var paused = false
    @Published var pet = PetSettings() {
        didSet {
            guard oldValue != pet else { return }
            defaults.set(try? JSONEncoder().encode(pet),forKey:PetSettings.key)
            refresh()
            onChange?()
        }
    }
    @Published var editingPet = false { didSet { refresh() } }
    @Published var petBudget = Budget()
    let companion = CompanionDriver()
    let ledge = WindowKitten()
    let audio = AuroraSound()
    @Published var soundMode = 0 {
        didSet {
            // Microphone modes require explicit selection again after launch.
            defaults.set(soundMode == 1 ? 1 : 0,forKey:"auroraSystem")
            refresh()
        }
    }
    @Published var ledgeOn = false {
        didSet {defaults.set(ledgeOn,forKey:"ledgeKitten"); refresh()}
    }
    @Published var eco = false {didSet{defaults.set(eco,forKey:"eco"); refresh()}}
    @Published var fa = false {didSet{defaults.set(fa,forKey:"fa")}}
    @Published var status = ""
    @Published var hint = ""
    var anchors = [String:[CGPoint]]()
    @Published var power = ""
    @Published var login = SMAppService.mainApp.status == .enabled
    private let defaults = CommandLine.arguments.contains("--smoke-test")
        ? UserDefaults(suiteName:"DeskAlive.Tests."+UUID().uuidString)! : UserDefaults.standard
    var profiles = [String:Profile]()
    private var photos = [String:String]()
    private var desktops = [String:DesktopWindow]()
    let preview = Surface(frame:NSRect(x:0,y:0,width:600,height:340))
    var sleeping = false
    private var timer: Timer?
    private var lastHour = -1
    private var battery = false
    private var lastPower = -10.0
    private lazy var weekly = WeeklyReport(defaults)
    private var reporting = false
    var reportInfo:String {
        local("After activation, a visible wallpaper sends a weekly activity report. It includes macOS, a first-report flag and a random receipt renewed each week. No device ID, file names or screenshots. Offline use still works.",
              "بعد از فعال‌سازی، وقتی والپیپر دیده می‌شه، هر هفته یک گزارش فعالیت ارسال می‌شه. گزارش شامل نام سیستم‌عامل، اولین گزارش بودن و یک کد تصادفی هفتگیه. شناسهٔ دستگاه، نام فایل و تصویر صفحه ارسال نمی‌شه. برنامه آفلاین هم کار می‌کنه.")
    }
    var onChange: (() -> Void)?

    init() {
        pet = PetSettings.read(from:defaults)
        ledgeOn = defaults.bool(forKey:"ledgeKitten")
        soundMode = defaults.integer(forKey:"auroraSystem")==1 ? 1 : 0
        if let d = defaults.data(forKey:"profiles"), let saved = try? JSONDecoder().decode([String:Profile].self,from:d) {
            profiles = saved.filter { $0.value.safe }
        }
        photos = defaults.dictionary(forKey:"photos") as? [String:String] ?? [:]
        eco = defaults.bool(forKey:"eco"); fa = defaults.bool(forKey:"fa")
        preview.preview = true
        preview.place = { [weak self] kind,anchor in
            guard let self=self else {return}
            var p=self.selection
            p.setHome(for:kind,at:anchor)
            self.selection=p
        }
        preview.drag = { [weak self] point in
            guard let self = self else {return}
            var next = self.selection
            next.rugX = point.x; next.rugY = point.y
            self.selection = next
        }
    }
    func start(test: Bool = false) {
        reporting = !test && !CommandLine.arguments.contains("--smoke-test") && ProcessInfo.processInfo.environment["GITHUB_ACTIONS"] != "true"
        topology()
        if !test && defaults.bool(forKey:"resume") { activate(true) }
        timer = Timer.scheduledTimer(withTimeInterval:1,repeats:true) { [weak self] _ in self?.refresh() }
        timer?.tolerance = 0.22
    }
    func choose(_ key: String) {
        hint = ""
        target = key; selection = profiles[key] ?? Profile()
    }
    func topology() {
        anchors.removeAll(); hint = ""
        let list = NSScreen.screens
        let keys = list.map(screenID)
        screens = list
        if !keys.contains(target), let first = keys.first { choose(first) }
        guard running else { apply(); return }
        for key in Array(desktops.keys) where !keys.contains(key) { remove(key) }
        for s in list {
            let key = screenID(s)
            if let old = desktops[key] { old.setFrame(s.frame,display:false) }
            else {
                let window = DesktopWindow(s)
                desktops[key] = window
                if !CommandLine.arguments.contains("--smoke-test") {
                    window.surface.place = { [weak self] kind,anchor in
                        guard let self=self else {return}
                        var profile=self.profiles[key] ?? Profile()
                        profile.setHome(for:kind,at:anchor)
                        if self.target == key {self.selection=profile}
                        else if profile.safe {
                            self.profiles[key]=profile
                            self.defaults.set(try? JSONEncoder().encode(self.profiles),forKey:"profiles")
                            self.apply()
                        }
                    }
                }
                assign(window.surface,key)
                window.orderFrontRegardless()
                window.surface.paint(force:true)
            }
        }
        apply()
    }
    func activate(_ value:Bool) {
        if value && reporting && !defaults.bool(forKey:"weeklyNotice.v1") {
            let notice = NSAlert()
            notice.messageText = local("Weekly activity report","گزارش هفتگی فعالیت")
            notice.informativeText = reportInfo
            notice.addButton(withTitle:local("Activate wallpaper","فعال‌سازی والپیپر"))
            notice.addButton(withTitle:local("Keep preview only","فقط پیش‌نمایش"))
            NSApp.activate(ignoringOtherApps:true)
            guard notice.runModal() == .alertFirstButtonReturn else {
                defaults.set(false,forKey:"resume")
                return
            }
            defaults.set(true,forKey:"weeklyNotice.v1")
        }
        running = value; paused = false; defaults.set(value,forKey:"resume")
        if value { topology() }
        else { for key in Array(desktops.keys) { remove(key) }; refresh() }
        onChange?()
    }
    private func remove(_ key:String) {
        guard let w = desktops.removeValue(forKey:key) else {return}
        w.surface.stop(); w.orderOut(nil); w.close()
    }
    func setPaused(_ pause:Bool) {
        paused = pause;refresh();onChange?()
    }
    func toss() {
        preview.world.motion.toss(0.8)
        desktops[target]?.surface.world.motion.toss(0.8)
    }
    func local(_ en:String,_ persian:String) -> String { fa ? persian : en }
    func assign(_ view:Surface,_ key:String) {
        var p = profiles[key] ?? Profile()
        p.scene = p.at(Calendar.current.component(.hour,from:Date()))
        let next = [0,9,16].contains(p.scene) ? anchors[key] : nil
        if view.world.icons != next { view.world.icons = next;view.changed = true }
        let screenWidth: CGFloat = screens.first(where:{screenID($0)==key})?.frame.width ?? 0
        view.referenceWidth = Double(screenWidth)
        let file = [11,24].contains(p.scene) ? photos[key].map { URL(fileURLWithPath:$0) } : nil
        if p != view.profile || file != view.photo {
            if view.profile.scene != p.scene {view.cancelPal()}
            view.profile = p; view.photo = file;view.changed = true
        }
    }
    func apply() {
        assign(preview,target)
        for (key,w) in desktops { assign(w.surface,key) }
        lastHour = Calendar.current.component(.hour,from:Date())
        refresh()
    }
    func refresh() {
        if lastHour != Calendar.current.component(.hour,from:Date()) { apply();return }
        let info = ProcessInfo.processInfo
        if info.systemUptime-lastPower > 15 {
            lastPower = info.systemUptime
            if let source = IOPSCopyPowerSourcesInfo()?.takeRetainedValue() {
                battery = (IOPSGetProvidingPowerSourceType(source)?.takeUnretainedValue() as String?) == "Battery Power"
            }
        }
        var b = Budget()
        b.screens = max(1,desktops.count)
        b.paused = paused || sleeping
        b.battery = battery; b.lowPower = info.isLowPowerModeEnabled
        b.warm = info.thermalState.rawValue >= ProcessInfo.ThermalState.serious.rawValue
        b.critical = info.thermalState == .critical
        b.eco = eco; b.reducedMotion = NSWorkspace.shared.accessibilityDisplayShouldReduceMotion
        if petBudget != b { petBudget = b }
        var overlay = b
        overlay.visible = !editingPet && !CommandLine.arguments.contains("--smoke-test")
        companion.apply(pet,budget:overlay)
        let message = b.fps == 0 ? local("Paused","متوقف") : b.fps <= 12 ? local("Eco","کم‌مصرف") : local("Balanced","متعادل")
        if power != message { power = message }
        var previewPlan = b
        previewPlan.visible = !editingPet
        let live = !CommandLine.arguments.contains("--smoke-test") && !CommandLine.arguments.contains("--self-test")
        var audible = false
        for surface in [preview] + desktops.values.map({$0.surface}) {
            surface.audio = audio
            surface.followSound = live && soundMode != 0
            surface.setBudget(surface === preview ? previewPlan : b)
            if surface.rate > 0 && surface.profile.scene == 25 {audible=true}
        }
        audio.configure(live && audible ? soundMode : 0)
        ledge.apply(live && running && ledgeOn && !editingPet,b)
        if reporting && running && !paused && !sleeping && b.fps > 0 {
            weekly.tick(visible:desktops.values.contains {
                $0.isVisible && $0.occlusionState.contains(.visible) && $0.surface.updates > 0
            })
        }
    }
    func toggleLogin() {
        do {
            if login { try SMAppService.mainApp.unregister() }
            else { try SMAppService.mainApp.register() }
            login = SMAppService.mainApp.status == .enabled
            status = SMAppService.mainApp.status == .requiresApproval ?
                local("Allow DeskAlive in Login Items.","اجازه را در Login Items تأیید کن.") : ""
        } catch {status = error.localizedDescription}
    }
    func file(_ action:Int) {
        do {
            if action == 0 {
                let panel = NSSavePanel(); panel.nameFieldStringValue = "Scene.deskalive-mac"
                if panel.runModal() == .OK, let url = panel.url {
                    try JSONEncoder().encode(selection).write(to:url,options:.atomic)
                }
            } else if action == 3 { photos[target] = nil }
            else {
                let panel = NSOpenPanel(); panel.canChooseDirectories = false
                if action == 2 { panel.allowedContentTypes = [.png,.jpeg,.heic] }
                guard panel.runModal() == .OK, let url = panel.url else {return}
                if action == 2 { photos[target] = url.path }
                else {
                    let size = try url.resourceValues(forKeys:[.fileSizeKey]).fileSize ?? Int.max
                    guard size <= 8192 else {throw CocoaError(.fileReadTooLarge)}
                    let p = try JSONDecoder().decode(Profile.self,from:Data(contentsOf:url))
                    guard p.safe else {throw CocoaError(.fileReadCorruptFile)}
                    selection = p
                }
            }
            defaults.set(photos,forKey:"photos"); apply();status = ""
        } catch { status = error.localizedDescription }
    }
}
