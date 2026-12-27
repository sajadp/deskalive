import AppKit
import QuartzCore

// Ballistic coffee in the local wallpaper coordinates, independent of the mug
// after launch. Only the nine reusable layers are touched while spilling.
struct CoffeeSpill {
    static let vx: [Double] = [-88, -74, -61, -36, -13, 19, 44, 68, 90]
    static let vy: [Double] = [220, 312, 268, 345, 213, 289, 330, 231, 275]
    let start: CGPoint
    let sip: Double
    func sample(_ i: Int, _ age: Double) -> (point: CGPoint, r: Double, h: Double)? {
        guard age >= 0, age < 1.46, Self.vx.indices.contains(i) else { return nil }
        let x = start.x + Double(i-4)*4.7 + Self.vx[i]*age
        let y = start.y - Self.vy[i]*age + 371.25*age*age
        guard y < 146 else { return nil }
        let r = 3.1 + Double(i*5%7)*0.47
        let h = r*(1 + min(0.65, abs(age*742.5-Self.vy[i])/620))
        return (CGPoint(x:x,y:y),r,h)
    }
}

struct PalState {
    var home = CGPoint.zero
    var grip = CGRect.zero
    var held: CGPoint?
    var hit = -80.0
    var spill: CoffeeSpill?
    var rim = CGPoint(x:-35, y:0)
    var shock = 0.0
    mutating func tap(_ scene:Int,_ time:Double) {
        if scene == 17 {
            guard time-hit >= 0.7 else { return }
            spill = CoffeeSpill(start:rim,sip:drink)
        }
        hit = time
    }
    var walkFrom = 0.0
    var unit = 1.0, left = 0.0, right = 0.0, upL = 0.0, upR = 0.0
    var jump = 0.0, drink = 0.0, level = 0.0
    var travel: Double { (left+right)*0.5 }
    var lift: Double { (upL+upR)*0.36 }
    var roll: Double { (upL-upR)*0.215*Double.pi/180 }
    func hitTest(_ p: CGPoint) -> Bool {
        guard grip.width>0,grip.height>0 else {return false}
        return hypot((p.x-grip.midX)/grip.width,(p.y-grip.midY)/grip.height) <= 0.5
    }
    mutating func update(_ p:Profile,_ size:CGSize,_ t:Double,_ dt:Double) {
        let w = size.width, h = size.height
        guard w>0,h>0 else {return}
        unit = min(w/464,h/540)
        func ease(_ v:Double)->Double { let a=min(1,max(0,v));return a*a*(3-2*a) }
        let sip = t.truncatingRemainder(dividingBy:6)
        let since = t-hit
        jump = since>=0 && since<0.76 ? sin(Double.pi*since/0.76) : 0
        drink = ease(min(sip,2-sip)*2.5)
        if p.scene == 17, hit >= 0 {
            jump = since >= 0 && since < 0.6 ? sin(.pi*since/0.6) : 0
            shock = 1 - ease((since-1.1)/0.2)
            let slow = (since-4).truncatingRemainder(dividingBy:6)
            drink = since < 4 ? (spill?.sip ?? 0)*(1-ease(since/0.16)) : ease(min(slow,2-slow)*2.5)
            if held != nil || since >= 1.46 { spill = nil }
        }
        if p.scene == 13 {
            if since<1.32 {drink = max(drink,1.33*sin(Double.pi*since/1.32))}
            if since<1.32 || sip<2 {level = (level+dt*(since<1.32 ? 0.29 : 0.095)).truncatingRemainder(dividingBy:1)}
            home = CGPoint(x:w-156*unit,y:h)
            grip = CGRect(x:home.x-76*unit,y:h-285*unit,width:132*unit,height:220*unit)
            return
        }
        let aim = held ?? p.home
        let hw = (p.scene == 17 ? 159.0 : p.scene == 14 ? 131.0 : 147.0)*unit
        let hh = (p.scene == 17 ? 197.0 : p.scene == 14 ? 194.0 : 200.0)*unit
        home = CGPoint(x:min(w-hw,max(hw,w*aim.x)), y:min(h-hh,max(hh,h*aim.y)))
        let bound = max(0,min(1,min(home.x-hw,w-hw-home.x)/(40*unit)))
        let scale = held == nil ? bound : 0
        let phase = max(0,t-walkFrom).truncatingRemainder(dividingBy:12)
        let stops = [0.0,-1.0,0.0,1.0,0.0]
        let n = min(3,Int(phase/3))
        let step = (stops[n+1]-stops[n])*0.5
        let progress = min(2,max(0,(phase.truncatingRemainder(dividingBy:3)-0.93)/0.92))
        let pair = progress<1 ? 0.0 : 1.0
        let a = min(1,(progress-pair)*2), b = max(0,(progress-pair)*2-1)
        let l = step<0 ? a : b, r = step<0 ? b : a
        left = 38*scale*(stops[n]+(pair+ease(l))*step)
        right = 38*scale*(stops[n]+(pair+ease(r))*step)
        upL = 5*sin(Double.pi*l)*scale; upR = 5*sin(Double.pi*r)*scale
        let rx = (p.scene == 17 ? 66.0 : p.scene == 14 ? 69.0 : 80.0)*unit
        grip = CGRect(x:home.x+travel*unit-rx,y:home.y-118*unit,width:2*rx,height:236*unit)
    }
}

extension Canvas {
    func palNode(_ key:String,_ parent:CALayer,_ x:Double,_ y:Double,_ scale:Double=1,_ angle:Double=0)->CALayer {
        let l=item(key,parent)
        l.anchorPoint = .zero; l.position = CGPoint(x:x,y:y)
        l.setAffineTransform(CGAffineTransform(rotationAngle:angle).scaledBy(x:scale,y:scale))
        return l
    }
    @discardableResult
    func palPart(_ n:Int,_ parent:CALayer,_ x:Double,_ y:Double,_ divisor:Double=1)->CALayer {
        let l = item("part\(n)",parent)
        if l.contents == nil,let b = pose?.frame(n) {
            l.contents = b
            l.bounds = CGRect(x:0,y:0,width:Double(b.width)/divisor,height:Double(b.height)/divisor)
        }
        l.anchorPoint = .zero;l.position = CGPoint(x:x,y:y)
        return l
    }
    func palLine(_ key:String,_ parent:CALayer,_ start:CGPoint,_ a:CGPoint,_ b:CGPoint,_ end:CGPoint,_ width:Double,_ rgb:Int,_ alpha:Double=1) {
        let l = item(key,parent,shape:true) as! CAShapeLayer
        let p = CGMutablePath();p.move(to:start);p.addCurve(to:end,control1:a,control2:b)
        l.anchorPoint = .zero;l.position = .zero;l.fillColor = nil
        l.strokeColor=color(rgb,alpha);l.lineCap = .round;l.lineWidth=width;l.path=p
    }
    func drawPal() {
        let t=motion.time
        let aimX = tanh((motion.x*width-pal.home.x)/(173*pal.unit))
        let aimY = tanh((motion.y*height-pal.home.y+(id == 13 ? 248 : 85)*pal.unit)/(132*pal.unit))
        if id == 13 {
            var sip = SipPose(t,aimX,aimY,motion.smile)
            let gulp = pal.drink*(0.82+0.18*sin(t*11))
            sip.cupY = 3*sin(t*1.83)-49*gulp-6*aimY
            sip.breath = 16*aimY+4*sin(t*1.7)-9*gulp
            bear(sip,pal.home.x,pal.home.y-270*pal.unit,pal.unit)
            return
        }
        let root = palNode("anchor",layer,pal.home.x,pal.home.y,pal.unit)
        if id == 17 {coffee(root,aimX,aimY);return}
        let capy=id == 14
        let z=capy ? 0.337 : 0.286
        let px=capy ? 375.0 : 368.0,py=capy ? 985.0 : 1125.0
        let ground=capy ? 167.0 : 161.0
        let bottom = ground-((capy ? 1045.0 : 1228.0)-py)*z-pal.lift
        let x=pal.travel
        let shake=pal.jump*sin((t-pal.hit)*26)*8
        let tilt=pal.roll+(1.85*aimX+shake*0.34)*Double.pi/180
        disc("base",x,ground+6,226,20,0x243d32,0.1,parent:root)
        for i in 0...1 {
            let first=i == 0
            let xf=capy ? (first ? 293.0 : 458.0) : (first ? 248.0 : 435.0)
            let xh=capy ? (first ? 300.0 : 450.0) : (first ? 260.0 : 437.0)
            let yh=capy ? 986.0 : 1122.0
            let length=(capy ? 1045.0 : first ? 1225.0 : 1230.0)-yh
            let a=capy ? (first ? 211.0 : 375.0) : (first ? 160.0 : 340.0)
            let b=capy ? 931.0 : 1083.0
            let off=first ? pal.left : pal.right,up=first ? pal.upL : pal.upR
            disc("floor\(i)",(xf-px)*z+off,ground+5,50,8,0x203d2c,0.16,parent:root)
            let leg=palNode("shin\(i)",root,(xh-px)*z+x,bottom+(yh-py)*z)
            leg.setAffineTransform(CGAffineTransform(a:z,b:0,c:(off-x)/length,d:z+(pal.lift-up)/length,tx:0,ty:0))
            palPart(2+i,leg,a-xh,b-yh)
        }
        let chest=palNode("chest",root,x,bottom,z,tilt)
        let breath = 1+(3*sin(t*1.66)+pal.jump*13-11*aimY)*0.0014
        chest.setAffineTransform(CGAffineTransform(rotationAngle:tilt).scaledBy(x:z,y:z*breath))
        let body=palNode("coat",chest,-px,-py)
        palPart(1,body,0,0)
        for i in 0...1 {
            let first=i == 0
            let cx=capy ? (first ? 336.0 : 394.0) : (first ? 225.0 : 408.0)
            let cy=capy ? (first ? 278.0 : 273.0) : (first ? 474.0 : 466.0)
            let x=cx+aimX*(capy ? 12 : first ? 26 : 40),y=cy+aimY*(capy ? 8 : 19)
            let r=capy ? 26.0 : 34.0
            disc("eye\(i)",x,y,r,r,capy ? 0x653215 : 0x131310,parent:body)
            if capy {disc("iris\(i)",x,y,18,18,0x171008,parent:body)}
            disc("spark\(i)",x+4,y-4,5.6,5.6,0xffffff,parent:body)
        }
        let ox=capy ? 278.0 : 128.0,oy=capy ? 244.0 : 397.0
        let lids=palPart(4,body,ox,oy)
        let cut = (lids.mask as? CAShapeLayer) ?? CAShapeLayer()
        let path=CGMutablePath()
        let h=(capy ? 269.0 : 460.0)-oy+motion.blink*(capy ? 57 : 90)+pal.jump*11
        path.addRect(CGRect(x:0,y:0,width:lids.bounds.width/2,height:h))
        path.addRect(CGRect(x:lids.bounds.width/2,y:0,width:lids.bounds.width/2,height:h-9))
        cut.frame=lids.bounds;cut.path=path;lids.mask=cut
        if capy {
            let spin=palNode("spin",body,184,612,1,t*15)
            for i in 0..<3 {
                let blade=palNode("blade\(i)",spin,0,0,1,Double(i)*2.094)
                disc("rotor\(i)",51,0,38,19,0xdbfbff,0.45,parent:blade)
            }
            for i in 0..<4 {
                let u=(t*1.35+Double(i)/4).truncatingRemainder(dividingBy:1)
                let x=250+78*u,y=550+24*Double(i)
                palLine("wind\(i)",body,CGPoint(x:x,y:y),CGPoint(x:x+12,y:y-8),CGPoint(x:x+29,y:y-18),CGPoint(x:x+49,y:y-10),5,0xffffff,0.71*sin(Double.pi*u))
            }
        }
    }
    func coffee(_ root:CALayer,_ x:Double,_ y:Double) {
        let t=motion.time,hop=pal.jump*47
        let stand=palNode("ground",root,pal.travel,146,0.825)
        let origin=palNode("feet",stand,-364,-826)
        disc("coffeeShadow",364,830,246-hop,20,0x1f3833,0.18,parent:origin)
        palPart(2,origin,290+(pal.left-pal.travel)/0.825,797-(pal.upL+hop)/0.825,3)
        palPart(3,origin,376+(pal.right-pal.travel)/0.825,797-(pal.upR+hop)/0.825,3)
        let torso=palNode("sip",origin,364,812-(pal.lift+hop)/0.825,1,pal.roll+x*0.035)
        let body=palNode("cat",torso,-364,-812)
        for i in 0...1 {
            let wag = (1-pal.shock)*18*sin(t*2.6) + 10*pal.shock*sin(t*14)
            let end=CGPoint(x:516+wag,y:726-pal.shock*25)
            palLine("tail\(i)",body,CGPoint(x:440,y:798),CGPoint(x:480,y:806),CGPoint(x:501,y:768),end,i == 0 ? 29 : 2.6,i == 0 ? 0x0b0b0d : 0xffffff)
        }
        palPart(1,body,250,465,3)
        let up=pal.drink
        for i in 0...1 {
            let eye=palNode("eye\(i)",body,i == 0 ? 308 : 395,578)
            eye.setAffineTransform(CGAffineTransform(scaleX:1,y:max(0.04,1-max(motion.blink,up*0.63))))
            let d=64+10*pal.shock
            disc("white\(i)",0,0,d,d,0xffffff,parent:eye)
            disc("dot\(i)",17*x,17*(y*(1-up)+up*0.72),10-pal.shock*4,10-pal.shock*4,0x08080b,parent:eye)
        }
        let shake = 3*pal.shock*sin(t*50)
        let hand=palNode("mug",body,321+22*up,690-48*up+shake,1,-0.279*up-0.18*pal.jump)
        pal.rim = hand.convert(CGPoint(x:0,y:-40),to:root)
        palPart(4,hand,-73,-58,3)
        for i in 0...2 {
            let u=(t*0.45+Double(i)/3).truncatingRemainder(dividingBy:1)
            let sx = -21-u*55+Double(i)*8,sy = -54-u*95
            let w=sin(t*3+Double(i)*2)*9
            palLine("steam\(i)",hand,CGPoint(x:sx,y:sy),CGPoint(x:sx+w,y:sy-11),CGPoint(x:sx-w,y:sy-18),CGPoint(x:sx,y:sy-30),2.6,0xffffff,sin(Double.pi*u)*(1-up)*(1-pal.shock))
        }
        // Nodes are siblings of the entire cat, not children of the jumping torso.
        if let spill = pal.spill {
            let rain = palNode("coffeeRain",root,0,0)
            rain.isHidden = false
            for i in CoffeeSpill.vx.indices {
                let key = "drop\(i)", glint = "shine\(i)"
                guard let drop = spill.sample(i,t-pal.hit) else {
                    nodes[key]?.isHidden = true
                    nodes[glint]?.isHidden = true
                    continue
                }
                let x = drop.point.x, y = drop.point.y, r = drop.r, h = drop.h
                let alpha = min(1,(146-y)/18)
                disc(key,x,y,2*r,2*h,0x56301c,alpha,parent:rain).isHidden = false
                disc(glint,x-r*0.32,y-h*0.39,r*0.76,r*0.82,0xe29b54,0.88*alpha,parent:rain).isHidden = false
            }
        } else if let rain = nodes["coffeeRain"], !rain.isHidden {
            rain.isHidden = true
        }
    }
}
