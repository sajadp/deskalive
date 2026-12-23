import AppKit
import SwiftUI

final class Application: NSObject, NSApplicationDelegate, NSWindowDelegate {
    let store = Store()
    var panel: NSWindow!
    var menuItem: NSStatusItem!
    func applicationDidFinishLaunching(_ notification: Notification) {
        panel = NSWindow(contentRect:NSRect(x:0,y:0,width:996,height:654),
                         styleMask:[.titled,.closable,.resizable,.miniaturizable],
                         backing:.buffered,defer:false)
        panel.title = "DeskAlive"
        panel.isReleasedWhenClosed = false
        panel.delegate = self
        panel.contentView = NSHostingView(rootView:StudioView(store:store))
        panel.center()
        menuItem = NSStatusBar.system.statusItem(withLength:NSStatusItem.squareLength)
        menuItem.button?.image = NSImage(systemSymbolName:"square.stack.3d.up.fill",accessibilityDescription:"DeskAlive")
        store.onChange = { [weak self] in self?.menu() }
        let ws = NSWorkspace.shared.notificationCenter
        for note in [NSWorkspace.screensDidSleepNotification,NSWorkspace.willSleepNotification,NSWorkspace.sessionDidResignActiveNotification] {
            ws.addObserver(self,selector:#selector(sleeping),name:note,object:nil)
        }
        for note in [NSWorkspace.screensDidWakeNotification,NSWorkspace.didWakeNotification,NSWorkspace.sessionDidBecomeActiveNotification] {
            ws.addObserver(self,selector:#selector(awake),name:note,object:nil)
        }
        let nc = NotificationCenter.default
        nc.addObserver(self,selector:#selector(changed),name:NSApplication.didChangeScreenParametersNotification,object:nil)
        nc.addObserver(self,selector:#selector(visibility),name:NSWindow.didChangeOcclusionStateNotification,object:nil)
        if CommandLine.arguments.contains("--smoke-test") {
            guard let screen = NSScreen.screens.first else { fatalError("WindowServer unavailable") }
            store.choose(screenID(screen))
            open()
            DispatchQueue.main.asyncAfter(deadline:.now()+0.9) {
                guard self.panel.isVisible, let v = self.panel.contentView else {fatalError("No panel")}
                self.store.selection = Profile(scene:23)
                self.store.preview.paint(force:true)
                precondition(self.store.preview.world.id == 23)
                self.store.setPaused(true); self.store.setPaused(false)
                let test = DesktopWindow(screen)
                precondition(test.ignoresMouseEvents && !test.canBecomeKey)
                precondition(test.level.rawValue < Int(CGWindowLevelForKey(.desktopIconWindow)))
                test.close()
                let rep = v.bitmapImageRepForCachingDisplay(in:v.bounds)!
                v.cacheDisplay(in:v.bounds,to:rep)
                try! rep.representation(using:.png,properties:[:])!.write(to:URL(fileURLWithPath:"Evidence/Studio.png"))
                print("PASS AppKit panel, preview switch, pause and click-through window configuration")
                exit(0)
            }
            return
        }
        store.start(); menu()
        if !store.running { open() }
    }
    @objc func sleeping(_ n:Notification) { store.sleeping = true; store.refresh() }
    @objc func awake(_ n:Notification) { store.sleeping = false; store.topology() }
    @objc func changed(_ n:Notification) { store.topology() }
    @objc func visibility(_ n:Notification) { store.refresh() }
    @objc func open() { NSApp.activate(ignoringOtherApps:true); panel.makeKeyAndOrderFront(nil) }
    @objc func pause() { store.setPaused(!store.paused) }
    @objc func activate() { store.activate(!store.running) }
    @objc func quit() { NSApp.terminate(nil) }
    func menu() {
        let m = NSMenu()
        func add(_ title:String, _ action:Selector) {
            let row = m.addItem(withTitle:title,action:action,keyEquivalent:"")
            row.target = self
        }
        add(store.local("Open DeskAlive","باز کردن DeskAlive"),#selector(open))
        if store.running { add(store.paused ? store.local("Resume","ادامه") : store.local("Pause","توقف"),#selector(pause)) }
        add(store.running ? store.local("Deactivate","غیرفعال‌سازی") : store.local("Activate","فعال‌سازی"),#selector(activate))
        m.addItem(.separator())
        add(store.local("Quit","خروج"),#selector(quit))
        menuItem.menu = m
    }
    func applicationShouldHandleReopen(_ sender:NSApplication,hasVisibleWindows flag:Bool) -> Bool {open();return true}
    func windowWillClose(_ notification: Notification) { store.preview.stop() }
}

if CommandLine.arguments.contains("--self-test") {
    runTests()
    exit(0)
}
let app = NSApplication.shared
let delegate = Application()
app.delegate = delegate
app.setActivationPolicy(.accessory)
app.run()
