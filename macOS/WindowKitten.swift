import AppKit
import QuartzCore

final class KittenPanel:NSPanel {
    let sprite=CALayer()
    init(){
        super.init(contentRect:CGRect(x:0,y:0,width:160,height:160),
                   styleMask:[.borderless,.nonactivatingPanel],backing:.buffered,defer:false)
        isReleasedWhenClosed=false;isOpaque=false;backgroundColor = .clear
        hasShadow=false;hidesOnDeactivate=false;ignoresMouseEvents=true;isExcludedFromWindowsMenu=true
        animationBehavior = .none;level = .floating
        collectionBehavior=[.canJoinAllSpaces,.stationary,.ignoresCycle,.fullScreenNone]
        let view=NSView(frame:frame)
        view.layer=CALayer();view.wantsLayer=true;view.layer?.addSublayer(sprite)
        contentView=view
    }
    override var canBecomeKey:Bool {false}
    override var canBecomeMain:Bool {false}
    override func constrainFrameRect(_ frameRect:NSRect,to screen:NSScreen?)->NSRect{frameRect}
}

struct KittenPath {
    private(set) var x=0.0, y=0.0
    private var start=0.0, target=0.0, t=0.0, duration=0.0, side=1.0, lastAir=0.0
    private var edge=CGRect.zero
    private var action = -1
    private let actions=[0,1,2,3,4,0,2,1,5,4]
    private var index=0, fall=0.0, from=0.0
    func clamp(_ v:Double)->Double {max(0,min(1,v))}
    func ease(_ v:Double)->Double {let a=clamp(v);return a*a*(3-2*a)}
    mutating func advance(width:Double, ledge:CGRect, mouse:CGPoint, seconds:Double)->DAClimb {
        let dt=min(0.1,max(0.001,seconds))
        var p=DAClimb()
        if x==0 {x=width*0.68}
        if action==2 && (edge != ledge || ledge.isEmpty) {
            if y < -2 {fall=1;from=y}
            action = -1;duration=0
        }
        if fall>0 {
            fall=max(0,fall-dt*1.65);y=from*(1-pow(1-fall,2))
            p.air=sin(.pi*fall);p.load=sin(.pi*clamp((0.27-fall)/0.27))
        }else{
            if t>=duration {
                action=actions[index%actions.count];index+=1
                if action==2 && ledge.isEmpty {action=3}
                edge=ledge;t=0;duration=3.4;start=x
                side=x>width*0.5 ? -1 : 1
                target=max(65,min(width-65,start+side*min(164,width*0.28)))
                if action==2 {
                    side=edge.minX > width-edge.maxX ? 1 : -1
                    target=(side>0 ? edge.minX : edge.maxX)-side*48
                    duration=8.4+max(1.7,-edge.minY/72)+abs(target-start)/105
                }
                if action==3 {duration=2.3;target=start+(target-start)*0.62}
                if action==5 {duration=6}
            }
            t=min(duration,t+dt)
            let q=t/duration
            if action==0 {
                x=start+(target-start)*ease(q);p.speed=(target-start)*6*q*(1-q)/duration
            } else if action==1 {
                p.game=ease(t/0.33)*ease((duration-t)/0.42)
                p.tap=p.game*(0.5-0.5*cos(5.2*t))
            } else if action==3 {
                let j=clamp((t-0.46)/0.58)
                x=start+(target-start)*j;p.air=4*j*(1-j);y = -36*p.air
                p.load=ease(t/0.4)*(1-ease(j*4))+ease((j-0.85)/0.15)*(1-ease((t-1.04)/0.28))
            } else if action==4 {
                p.wash=ease(t/0.42)*ease((duration-t)/0.6)*(0.88+0.12*cos(t*6))
            } else if action==5 {
                p.sleep=ease(t/1.2)*ease((duration-t)/0.9)
            } else if action==2 {
                let run=1.4+abs(target-start)/105, a=clamp(t/run)
                let wall=side>0 ? edge.minX : edge.maxX
                let landing=wall+side*40
                let j=clamp((t-run)/0.6), climb=max(1.7,-edge.minY/72)
                let foot=min(-14,edge.maxY-6)
                let distance=max(0,foot-edge.minY-52)
                let steps=max(3,ceil(distance/16.8))
                p.pitch=distance/steps;p.step=steps*clamp((t-run-0.6)/climb)
                let beat=p.step-floor(p.step)
                p.gain=p.pitch*(floor(p.step)+0.18*beat+0.82*ease((beat-0.1)/0.85))
                let over=t-run-0.6-climb
                p.hang=ease(over/0.24);p.haul=ease((over-0.20)/0.78)
                let cross=ease((over-0.4)/0.79)
                let shift=26-4*sin(.pi*beat)-4*p.hang
                x=start+(target-start)*ease(a)+side*(48-shift)*j
                x+=(landing-x)*cross
                p.speed=(target-start)*6*a*(1-a)/run
                y=foot*j*(2-j)-24*j*(1-j)-p.gain
                y+=(edge.minY-y)*p.haul-13*sin(.pi*cross)
                p.wall=ease((j-0.51)/0.49)*(1-ease((over-0.61)/0.56))
                p.edge=(wall-x)*side;p.top=edge.minY-y
                p.air=4*j*(1-j);p.load=ease((t-run+0.26)/0.26)*(1-j)
                p.game=ease((over-1.32)/0.28)*ease((2.65-over)/0.28)
                p.tap=p.game*(0.5-0.5*cos(over*7))
                if over>3.1 {
                    let drop=clamp((over-3.1)/1.12)
                    x=landing+(target-landing)*drop
                    y=edge.minY*(1-drop*drop)-68*drop*(1-drop)
                    p.air=4*drop*(1-drop);p.load=sin(.pi*ease((over-4.22)/0.32))
                }
            }
        }
        p.x=x;p.side=side
        p.look=max(-1,min(1,(mouse.x-x)/142));p.up=max(-1,min(1,(mouse.y-y+30)/142))
        p.face=abs(p.speed)>1 ? (p.speed>0 ? 1 : -1) : max(-1,min(1,p.look*2.5))
        if p.game>0 || p.sleep>0 || p.wash>0 || p.air>0 || p.wall>0 || p.load>0 {p.face=side}
        if action==2 && t>duration-3.3 {p.face = -side}
        p.kick=max(-1,min(1,(p.air-lastAir)/dt*0.27));lastAir=p.air
        return p
    }
}

final class WindowKitten {
    private var panel:KittenPanel?, clock:Timer?
    private var handle:OpaquePointer?
    private var path=KittenPath()
    private var oldArea=CGRect.zero, wall=CGRect.zero
    private var last=0.0, probe=0.0, hidden=false
    private var rate=0
    func stop(){
        clock?.invalidate();clock=nil;rate=0
        panel?.orderOut(nil);panel=nil
        if let h=handle {DAKittenDestroy(h);handle=nil}
        oldArea = .zero;probe=0;last=0
    }
    deinit{stop()}
    func apply(_ enabled:Bool,_ budget:Budget){
        let fps=enabled ? budget.fps : 0
        if fps==rate{return}
        if fps==0 {stop();return}
        if handle==nil {handle=DAKittenCreate()}
        guard handle != nil else {return}
        if panel==nil {panel=KittenPanel()}
        rate=fps;clock?.invalidate()
        let timer=Timer(timeInterval:1/Double(fps),repeats:true){[weak self] _ in self?.tick()}
        clock=timer;RunLoop.main.add(timer,forMode:.common)
    }
    // Read the bounds of the foreground application's first regular window.
    // No window image, title, accessibility control or input injection.
    private func inspect(_ area:CGRect,_ scale:Double){
        wall = .zero;hidden=false
        guard let pid=NSWorkspace.shared.frontmostApplication?.processIdentifier,
              let entries=CGWindowListCopyWindowInfo([.optionOnScreenOnly,.excludeDesktopElements],kCGNullWindowID) as? [[String:Any]],
              let main=NSScreen.screens.first else {return}
        for entry in entries {
            guard entry[kCGWindowOwnerPID as String] as? Int32 == pid,
                  entry[kCGWindowLayer as String] as? Int == 0,
                  let rect=entry[kCGWindowBounds as String] as? [String:Any],
                  let box=CGRect(dictionaryRepresentation:rect as CFDictionary),
                  box.width>110*scale,box.height>98*scale else {continue}
            let b=CGRect(x:(box.minX-area.minX)/scale,y:(box.minY+area.minY-main.frame.maxY)/scale,
                         width:box.width/scale,height:box.height/scale)
            let width=area.width/scale
            if b.minX<=1 && b.maxX>=width-1 && b.maxY>=(-1) && b.minY<=(-area.height/scale+1) {hidden=true;return}
            if b.minX>=0 && b.maxX<=width && max(b.minX,width-b.maxX)>120 &&
                b.minY > -area.height/scale+94 && b.maxY<=4 {wall=b}
            return
        }
    }
    private func tick(){
        guard let panel=panel,let cat=handle,let screen=NSScreen.screens.first(where:{$0.frame.contains(NSEvent.mouseLocation)}) ?? NSScreen.main else {return}
        let now=ProcessInfo.processInfo.systemUptime,area=screen.visibleFrame
        let d=min(264,max(152,round(area.height*0.19))),scale=d/142
        if area != oldArea {oldArea=area;path=KittenPath();probe=0}
        if now>=probe {probe=now+0.23;inspect(area,scale)}
        if hidden {panel.orderOut(nil);return}
        let point=NSEvent.mouseLocation
        let mouse=CGPoint(x:(point.x-area.minX)/scale,y:(area.minY-point.y)/scale)
        let dt=last==0 ? 0.016 : min(0.09,now-last);last=now
        let pose=path.advance(width:area.width/scale,ledge:wall,mouse:mouse,seconds:dt)
        guard let image=DAKittenFrame(cat,pose,dt,Int32(min(768,d*screen.backingScaleFactor))) else {return}
        CATransaction.begin();CATransaction.setDisableActions(true)
        panel.setFrame(CGRect(x:round(area.minX+path.x*scale-d*0.5),y:round(area.minY-path.y*scale-41*scale),width:d,height:d),display:false)
        panel.sprite.frame=CGRect(x:0,y:0,width:d,height:d)
        panel.sprite.contents=image
        CATransaction.commit()
        if !panel.isVisible {panel.orderFrontRegardless()}
    }
}
