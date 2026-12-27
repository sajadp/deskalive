import AppKit

// A small non-key window in the desktop band. The wallpaper itself keeps
// ignoring clicks. Mouse coordinates are converted in the owning screen.
final class PalPanel:NSPanel {
    weak var ownerView:Surface?
    init(_ view:Surface) {
        super.init(contentRect:.zero,styleMask:[.borderless,.nonactivatingPanel],backing:.buffered,defer:false)
        ownerView=view
        isOpaque=false;hasShadow=false;hidesOnDeactivate=false;isReleasedWhenClosed=false
        backgroundColor=NSColor.black.withAlphaComponent(0.005)
        level=NSWindow.Level(rawValue:Int(CGWindowLevelForKey(.desktopIconWindow))+1)
        collectionBehavior=[.canJoinAllSpaces,.stationary,.ignoresCycle]
        isExcludedFromWindowsMenu=true
        contentView=PalInput(frame:.zero)
    }
    override var canBecomeKey:Bool {false}
    override var canBecomeMain:Bool {false}
    var point:CGPoint {
        guard let v=ownerView,let w=v.window else {return .zero}
        let p=v.convert(w.convertPoint(fromScreen:NSEvent.mouseLocation),from:nil)
        return CGPoint(x:p.x,y:v.bounds.height-p.y)
    }
    func sync(_ rect:CGRect) {
        guard let v=ownerView,let w=v.window,!rect.isEmpty else {orderOut(nil);return}
        let r=CGRect(x:rect.minX,y:v.bounds.height-rect.maxY,width:rect.width,height:rect.height)
        let target=w.convertToScreen(v.convert(r,to:nil))
        if !v.world.pal.hitTest(point){if isVisible {orderOut(nil)};return}
        if frame != target {setFrame(target,display:false)}
        if !isVisible {orderFrontRegardless()}
    }
}
private final class PalInput:NSView {
    override func acceptsFirstMouse(for event:NSEvent?) -> Bool {true}
    override func mouseDown(with event:NSEvent) {
        if let w=window as? PalPanel {w.ownerView?.begin(w.point)}
    }
    override func mouseDragged(with event:NSEvent) {
        if let w=window as? PalPanel {w.ownerView?.move(w.point)}
    }
    override func mouseUp(with event:NSEvent) {
        if let w=window as? PalPanel {w.ownerView?.move(w.point);w.ownerView?.finish()}
    }
}
