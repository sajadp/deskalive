import SwiftUI
import AppKit

func petName(_ id: Int,_ fa: Bool) -> String {
    let names = fa ? ["گربه","سگ","هشت‌پا","خرگوش","مرغ","اردک","گوسفند"] :
                     ["Cat","Dog","Octopus","Rabbit","Hen","Duck","Sheep"]
    return names[id]
}

private enum Portraits {
    static let images: [CGImage?] = (0..<7).map { species -> CGImage? in
        guard let actor = CompanionActor() else { return nil }
        _ = actor.advance(CGPoint(x:240,y:200), CGRect(x:0,y:0,width:480,height:300),0.016,unit:1)
        return actor.image(species,1.35,effects:false)
    }
}

struct PetStudio: View {
    @ObservedObject var store: Store
    @State private var draft: PetSettings
    @State private var bones = false
    @State private var typeDemo = 0
    @State private var dark = true
    init(store: Store) {
        self.store = store
        _draft = State(initialValue:store.pet)
    }
    private func t(_ en: String,_ fa: String) -> String { store.local(en,fa) }
    var body: some View {
        VStack(alignment:.leading,spacing:13) {
            HStack {
                Label(t("Cursor pet","همراه ماوس"),systemImage:"pawprint.fill").font(.title2.bold())
                Spacer()
                Toggle(t("Show across apps","نمایش روی برنامه‌ها"),isOn:$draft.enabled).toggleStyle(.switch)
            }
            HStack(spacing:7) {
                ForEach(0..<7,id:\.self) { i in
                    Button { draft.species = i } label: {
                        VStack(spacing:0) {
                            if let thumb = Portraits.images[i] {
                                Image(decorative:thumb,scale:2).resizable().frame(width:96,height:96)
                                    .frame(width:70,height:57).clipped()
                            }
                            Text(petName(i,store.fa)).font(.caption.weight(.medium))
                        }.frame(width:84,height:84)
                            .background(Color.accentColor.opacity(i == draft.species ? 0.18 : 0.05))
                            .overlay(RoundedRectangle(cornerRadius:12)
                                .stroke(i == draft.species ? Color.accentColor : Color.clear,lineWidth:2))
                            .clipShape(RoundedRectangle(cornerRadius:12))
                    }.buttonStyle(.plain)
                }
            }
            ZStack {
                (dark ? Color(red:0.14,green:0.13,blue:0.24) : Color(red:0.92,green:0.90,blue:0.99))
                PetPreview(settings:draft,plan:store.petBudget,bones:bones,demo:typeDemo)
            }.frame(height:230).clipShape(RoundedRectangle(cornerRadius:16))
            HStack {
                Toggle(t("Skeleton","اسکلت"),isOn:$bones)
                Toggle(t("Dark background","زمینهٔ تیره"),isOn:$dark)
                Spacer()
                Button(t("Try typing","آزمایش تایپ")) { typeDemo += 1 }
            }
            HStack {
                Text(t("Size","اندازه"))
                Slider(value:Binding(get:{ Double(draft.percent) },set:{ draft.percent = Int($0) }),
                       in:65...145,step:5).frame(width:160)
                Text("\(draft.percent)%").monospacedDigit().frame(width:50)
                Spacer()
                Toggle(t("Effects","افکت‌ها"),isOn:$draft.effects)
                Toggle(t("Type along","همراهی هنگام تایپ"),isOn:$draft.typing)
            }
            Text(t("Try a fast circle or double-click for hearts. Birds peck on left-click and tap a wing on right-click. Typing uses timing only. No keys or text are read.",
                   "ماوس رو تند بچرخون یا برای قلب دوبار کلیک کن. پرنده با کلیک چپ نوک می‌زنه و با راست از بالش استفاده می‌کنه. برای تایپ فقط زمان فعالیت بررسی می‌شه. کلید یا متن خونده نمی‌شه."))
                .font(.callout).foregroundColor(.secondary).fixedSize(horizontal:false,vertical:true)
            Divider()
            HStack {
                Text(t("Works without a wallpaper","مستقل از والپیپر")).foregroundColor(.secondary)
                Spacer()
                Button(t("Cancel","انصراف")) { store.editingPet = false }.keyboardShortcut(.cancelAction)
                Button(draft.enabled ? t("Save and activate","ذخیره و فعال‌سازی") : t("Save","ذخیره")) {
                    store.pet = draft
                    store.editingPet = false
                }.buttonStyle(.borderedProminent).keyboardShortcut(.defaultAction)
            }
        }.padding(20).frame(width:678)
            .background(Color(nsColor:.windowBackgroundColor))
            .tint(Color(red:0.39,green:0.26,blue:0.86))
            .environment(\.layoutDirection, store.fa ? .rightToLeft : .leftToRight)
    }
}

private struct PetPreview: NSViewRepresentable {
    let settings: PetSettings
    let plan: Budget
    let bones: Bool
    let demo: Int
    func makeNSView(context: Context) -> PetStage { PetStage(frame:.zero) }
    func updateNSView(_ v: PetStage, context: Context) {
        v.update(settings,plan,bones,demo)
    }
    static func dismantleNSView(_ v: PetStage,coordinator: ()) { v.stop() }
}

final class PetStage: NSView {
    private(set) var renders = 0
    private var nextDraw = 0.0
    private let sprite = CALayer()
    private var actor = CompanionActor()
    private var timer: Timer?
    private var last = 0.0, demoUntil = 0.0, autoStart = 0.0
    private var input = PetInput()
    private var settings = PetSettings()
    private var plan = Budget()
    private var bones = false
    private var demo = 0, rate = 0
    private var interacted = false
    private var held: Int32 = 0
    private var previous: CGPoint?
    private var visibility: NSObjectProtocol?
    override init(frame: NSRect) {
        super.init(frame:frame)
        wantsLayer = true
        layer?.addSublayer(sprite)
    }
    required init?(coder: NSCoder) { fatalError() }
    override func viewDidMoveToWindow() {
        super.viewDidMoveToWindow()
        if let v = visibility { NotificationCenter.default.removeObserver(v);visibility = nil }
        if let win = window {
            visibility = NotificationCenter.default.addObserver(forName:NSWindow.didChangeOcclusionStateNotification,
                object:win,queue:.main) { [weak self] _ in self?.refresh() }
        }
        refresh()
    }
    func update(_ value: PetSettings,_ budget: Budget,_ show: Bool,_ newDemo: Int) {
        if settings.species != value.species || plan.reducedMotion != budget.reducedMotion {
            actor = CompanionActor();interacted = false;autoStart = 0
        }
        settings = value
        nextDraw = 0
        plan = budget
        bones = show
        if demo != newDemo { demo = newDemo; demoUntil = ProcessInfo.processInfo.systemUptime+3 }
        refresh()
    }
    private func refresh() {
        let visible = window?.occlusionState.contains(.visible) == true
        var stagePlan = plan
        // Pausing the wallpaper can still show a static sample of the pet.
        if stagePlan.paused && window != nil && visible {
            if renders == 0 && !stagePlan.critical { drawPet() }
        }
        stagePlan.visible = visible
        let fps = min(stagePlan.petRate,stagePlan.eco || stagePlan.battery ? 24 : 60)
        guard fps != rate else { return }
        stop()
        guard fps>0 else { return }
        rate = fps
        let t = Timer(timeInterval:1/Double(fps),repeats:true) { [weak self] _ in self?.drawPet() }
        RunLoop.main.add(t,forMode:.common);timer = t
    }
    func stop() { timer?.invalidate();timer = nil;last = 0;rate = 0 }
    deinit {
        timer?.invalidate()
        if let v = visibility { NotificationCenter.default.removeObserver(v) }
    }
    private func down(_ e: NSEvent,_ flag: Int32) {
        interacted = true;demoUntil = 0;held = flag;input.accept(e)
    }
    override func mouseDown(with event: NSEvent) { down(event,event.modifierFlags.contains(.control) ? 2 : 1) }
    override func rightMouseDown(with event: NSEvent) { down(event,2) }
    override func otherMouseDown(with event: NSEvent) { if event.buttonNumber == 2 { down(event,4) } }
    override func mouseUp(with event: NSEvent) { held = 0 }
    override func rightMouseUp(with event: NSEvent) { held = 0 }
    override func otherMouseUp(with event: NSEvent) { held = 0 }
    override func scrollWheel(with event: NSEvent) { input.accept(event);interacted = true;demoUntil = 0 }
    private func drawPet() {
        guard let window = window, let actor = actor,bounds.width>100,bounds.height>100 else { return }
        let now = ProcessInfo.processInfo.systemUptime
        let dt = last == 0 ? 1/60.0 : now-last
        last = now
        if autoStart == 0 { autoStart = now }
        let pos = convert(window.mouseLocationOutsideOfEventStream,from:nil)
        let inside = bounds.contains(pos)
        if inside && previous != pos { interacted = true }
        previous = pos
        var p = CGPoint(x:pos.x,y:bounds.height-pos.y)
        var (buttons,wheel) = input.take(held)
        let typing = now < demoUntil
        if (!inside && held == 0) || typing {
            let time = (now-autoStart).truncatingRemainder(dividingBy:6.4)
            let auto = !plan.reducedMotion && !typing && !interacted
            let x = auto ? 0.5+0.27*sin(min(time,4.0)*Double.pi/2) : 0.5
            p = CGPoint(x:bounds.width*x,y:bounds.height*0.68)
            if auto {
                if (1.3..<1.4).contains(time) || (2.1..<3.7).contains(time) { buttons = 1 }
                if time >= 4.7 && time-dt < 4.7 { wheel = 1 }
            }
        }
        let u = 1.48*settings.unit
        let pose = actor.advance(p,bounds,dt,unit:u,buttons:buttons,scroll:wheel,typing:typing,reduced:plan.reducedMotion,
                                 bird:settings.species == 4 || settings.species == 5)
        guard pose.active || now >= nextDraw else { return }
        var idle = plan
        idle.idle = true
        nextDraw = now + (pose.active ? 0 : 1/Double(max(1,idle.petRate)))
        guard let frame = actor.image(settings.species,u*window.backingScaleFactor,effects:settings.effects,bones:bones) else {return}
        let side = ceil(148*u)
        CATransaction.begin();CATransaction.setDisableActions(true)
        sprite.frame = CGRect(x:CGFloat(pose.x)-side/2,y:bounds.height-CGFloat(pose.y)-side/2,width:side,height:side)
        sprite.contents = frame
        renders += 1
        CATransaction.commit()
    }
}
