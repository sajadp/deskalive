import AppKit
import SwiftUI

struct LivePreview: NSViewRepresentable {
    let surface: Surface
    func makeNSView(context: Context) -> Surface { surface }
    func updateNSView(_ view: Surface, context: Context) {}
    func sizeThatFits(_ proposal: ProposedViewSize, nsView: Surface, context: Context) -> CGSize? {
        proposal.replacingUnspecifiedDimensions()
    }
}

struct StudioView: View {
    @ObservedObject var store: Store
    @State private var settings = false
    let accent = Color(red:0.39, green:0.26, blue:0.86)
    func t(_ en:String,_ fa:String) -> String { store.local(en,fa) }
    var id: Int {store.selection.scene}
    func choose(_ i:Int) {
        var s = store.selection
        s.scene = i; s.schedule = false
        store.selection = s
    }
    var body: some View {
        VStack(spacing:14) {
            HStack(spacing:10) {
                Image(systemName:"square.stack.3d.up.fill").font(.title).foregroundColor(accent)
                Text("DeskAlive").font(.system(size:21,weight:.bold))
                Text("MAC PREVIEW").font(.system(size:10,weight:.bold)).foregroundColor(.secondary)
                Spacer()
                Picker("",selection:Binding(get:{store.target},set:{store.choose($0)})) {
                    ForEach(Array(store.screens.enumerated()),id:\.offset) { i,s in
                        Text("\(i+1)  ·  \(s.localizedName)  ·  \(Int(s.frame.width))×\(Int(s.frame.height))")
                            .lineLimit(1).truncationMode(.middle).tag(screenID(s))
                    }
                }.labelsHidden().frame(width:288)
                 .help(store.screens.first(where:{screenID($0)==store.target})?.localizedName ?? "")
                Button(store.fa ? "English" : "فارسی") { store.fa.toggle();store.onChange?() }
                Button(action:{settings.toggle()}) { Image(systemName:"slider.horizontal.3") }
                    .help(t("Settings","تنظیمات")).popover(isPresented:$settings){ preferences }
            }
            HStack(alignment:.top,spacing:16) {
                ScrollView {
                    LazyVStack(spacing:5) {
                        Button(action:{store.editingPet = true}) {
                            HStack(spacing:10) {
                                Image(systemName:"pawprint.fill").font(.title2).foregroundColor(accent)
                                    .frame(width:44,height:40)
                                VStack(alignment:.leading,spacing:2) {
                                    Text(t("Cursor pet","همراه ماوس")).font(.headline)
                                    Text(store.pet.enabled ? petName(store.pet.species,store.fa) :
                                            t("Choose a companion","انتخاب حیوان"))
                                        .foregroundColor(.secondary).font(.caption)
                                }
                                Spacer()
                                Image(systemName:"chevron.forward").foregroundColor(accent)
                            }.padding(9).background(accent.opacity(0.10))
                              .clipShape(RoundedRectangle(cornerRadius:12))
                        }.buttonStyle(.plain)
                        Toggle(t("Window kitten","پیشی پنجره‌ها"),isOn:$store.ledgeOn)
                            .toggleStyle(.switch).padding(.horizontal,9)
                            .help(t("Activate a wallpaper to play on window edges.","بعد از فعال‌سازی روی لبهٔ پنجره‌ها بازی می‌کند."))
                        Divider().padding(.vertical,4)
                        ForEach(World.library) { world in
                            let selected = World.lookup(id).id == world.id
                            Button(action:{choose(world.id)}) {
                                HStack(spacing:10) {
                                    if let thumb = Images.get("tile\(world.id).jpg") {
                                        Image(decorative:thumb,scale:1).resizable().frame(width:66,height:40)
                                            .clipShape(RoundedRectangle(cornerRadius:7))
                                    }
                                    Text(t(world.name,world.fa)).font(.system(size:13,weight:.medium))
                                    Spacer()
                                    if selected { Image(systemName:"checkmark.circle.fill").foregroundColor(accent) }
                                }.padding(7).background(selected ? accent.opacity(0.13) : Color.clear)
                                    .clipShape(RoundedRectangle(cornerRadius:11)).contentShape(Rectangle())
                            }.buttonStyle(.plain)
                        }
                    }
                }.frame(width:235)
                VStack(alignment:.leading,spacing:12) {
                    LivePreview(surface:store.preview).frame(maxWidth:.infinity,maxHeight:.infinity)
                        .clipShape(RoundedRectangle(cornerRadius:16))
                        .overlay(RoundedRectangle(cornerRadius:16).stroke(Color.gray.opacity(0.16)))
                    HStack {
                        let selected = World.lookup(id)
                        Label(t(selected.name,selected.fa),systemImage:selected.symbol).font(.headline)
                        Spacer()
                        if store.selection.schedule { Image(systemName:"clock.badge.checkmark") }
                        Menu {
                            Button(t("Export preset","ذخیرهٔ تنظیمات")){store.file(0)}
                            Button(t("Import preset","ورود تنظیمات")){store.file(1)}
                            Button(t("Reset","بازنشانی")){store.selection = Profile(scene:id);store.file(3)}
                        } label:{Image(systemName:"ellipsis.circle")}.menuStyle(.borderlessButton).frame(width:44)
                    }
                    controls.frame(height:56,alignment:.top)
                    Divider()
                    HStack(spacing:12) {
                        Label(store.power,systemImage:"leaf.fill").foregroundColor(.secondary)
                        Button(t("Weekly report","گزارش هفتگی")) {
                            let info = NSAlert()
                            info.messageText = t("Weekly activity report","گزارش هفتگی فعالیت")
                            info.informativeText = store.reportInfo
                            info.runModal()
                        }.buttonStyle(.link).font(.caption)
                        Spacer()
                        if store.running {
                            Button(store.paused ? t("Resume","ادامه") : t("Pause","توقف")) { store.setPaused(!store.paused) }
                        }
                        Button(store.running ? t("Deactivate","غیرفعال کن") : t("Activate wallpaper","فعال‌سازی والپیپر")) {
                            store.activate(!store.running)
                        }.buttonStyle(.borderedProminent).controlSize(.large)
                    }
                }
            }
        }.padding(20).frame(minWidth:840,minHeight:544)
         .sheet(isPresented:$store.editingPet) { PetStudio(store:store) }
         .background(Color(nsColor:.windowBackgroundColor)).tint(accent)
         .environment(\.layoutDirection,store.fa ? .rightToLeft : .leftToRight)
    }
    @ViewBuilder var controls: some View {
        VStack(alignment:.leading) {
            if World.pals.contains(id) {
                Picker(t("Character","شخصیت"),selection:Binding(get:{id},set:choose)) {
                    Text(t("Bear","خرس")).tag(13)
                    Text(t("Capybara","کاپیبارا")).tag(14)
                    Text(t("Chick","جوجه")).tag(15)
                    Text(t("Coffee cat","گربهٔ قهوه‌خور")).tag(17)
                }.pickerStyle(.segmented).labelsHidden().frame(maxWidth:430)
            } else if id == 10 || id == 20 {
                Picker("",selection:Binding(get:{id},set:choose)) {
                    Text(t("Milo","میلو")).tag(10);Text(t("Miro","میرو")).tag(20)
                }.pickerStyle(.segmented).labelsHidden().frame(width:190)
            } else if [0,9,16].contains(id) {
                HStack {
                    Button(t("Align with Finder","هماهنگی با Finder")){store.align()}
                    Button(t("Original layout","چیدمان اولیه")){store.resetLayout()}
                }
            } else if id == 23 {
                Button(t("Toss yarn","پرتاب کاموا"),action:store.toss)
            } else if id == 22 {
                HStack { Text(t("Wind","باد"));Slider(value:$store.selection.wind,in:-1...1)
                    Text(t("Snow","برف"));Slider(value:$store.selection.strength) }
            } else if id == 24 || id == 11 {
                HStack {
                    Button(t("Photo…","عکس…")){store.file(2)}
                    Button(t("Original","اصلی")){store.file(3)}
                    if id == 24 {
                        Picker("",selection:$store.selection.style) {
                            Text(t("Toranj","ترنج")).tag(0)
                            Text(t("Lotus","نیلوفر")).tag(1)
                            Text(t("Chaharbagh","چهارباغ")).tag(2)
                        }.labelsHidden().frame(width:119)
                        Text(t("Size","اندازه")); Slider(value:$store.selection.zoom,in:0.25...0.95)
                    }
                }
            } else if id == 25 {
                SoundPicker(store:store,audio:store.audio)
            } else if id == 21 {
                HStack { Text(t("Intensity","شدت")); Slider(value:$store.selection.strength) }
            }
            if id != 25 {Text(hint).font(.callout).foregroundColor(.secondary)}
        }
    }
    var hint:String {
        if store.selection.schedule {return t("Following this display’s day and night schedule.","طبق برنامهٔ روز و شب این نمایشگر")}
        switch id {
        case 0,9,16: return store.hint.isEmpty ? t("Optional. Reads icon positions once, without moving files.","اختیاری است. فقط جای آیکن‌ها را یک بار می‌خواند.") : store.hint
        case 13: return t("Click the bear for a big sip.","روی خرس کلیک کن تا یک جرعه بنوشد.")
        case 14,15,17: return t("Drag to place. Click for a reaction.","برای جابه‌جایی بکش و برای واکنش کلیک کن.")
        case 10,20: return t("Move the pointer, then pause for a smile.","ماوس را حرکت بده و برای لبخند مکث کن.")
        case 23:return t("Stroke the kitten or flick the ball.","پیشی را نوازش کن یا به توپ ضربه بزن.")
        case 24:return t("Drag in the preview to place the rug. Hover near the corner to fold it.","فرش را در پیش‌نمایش جابه‌جا کن. برای تا زدن به گوشه نزدیک شو.")
        case 25:return t("Trace the sky or skim the lake.","ماوس را روی آسمان یا سطح دریاچه حرکت بده.")
        default:return t("Move the pointer across the scene.","ماوس را روی صحنه حرکت بده.")
        }
    }
    func schedule(_ title:String, _ scene:Binding<Int>, _ hour:Binding<Int>) -> some View {
        HStack {
            Picker(title,selection:scene) {
                ForEach(World.library) { w in Text(t(w.name,w.fa)).tag(w.id) }
            }
            Stepper(String(format:"%02d:00",hour.wrappedValue),value:hour,in:0...23).fixedSize()
        }
    }
    var preferences: some View {
        VStack(alignment:.leading,spacing:14) {
            Text(t("Playback","پخش")).font(.headline)
            Toggle(t("Always use Eco","همیشه کم‌مصرف"),isOn:$store.eco)
            Toggle(t("Launch at login","اجرا هنگام ورود"),isOn:Binding(get:{store.login},set:{_ in store.toggleLogin()}))
            Divider()
            Toggle(t("Day and night on this display","روز و شب این نمایشگر"),isOn:$store.selection.schedule)
            if store.selection.schedule {
                schedule(t("Day","روز"),$store.selection.day,$store.selection.sunrise)
                schedule(t("Night","شب"),$store.selection.night,$store.selection.sunset)
            }
            if !store.status.isEmpty { Text(store.status).font(.caption).foregroundColor(.secondary) }
            Divider()
            Text("DeskAlive · Sajad Parvaneh").font(.caption).foregroundColor(.secondary)
        }.padding(20).frame(width:360).toggleStyle(.switch)
    }
}
