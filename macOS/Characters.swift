import AppKit
import QuartzCore

extension Canvas {
    func face() {
        let puff = id == 13 || id == 14
        let s = min(height/540,width/412)
        let mid = width*0.5, base = height-270*s
        let paper = item("paper")
        paper.contentsGravity = .resize
        paper.bounds.size = CGSize(width:960*s,height:540*s)
        paper.position = CGPoint(x:mid,y:base)
        // Continue the two outermost columns on very wide displays.
        for sign in [-1.0,1.0] {
            let extra = max(0,(width-960*s)*0.5)
            let border = put("border\(sign)",mid+sign*(480*s+extra/2),base,extra,540*s)
            border.contents = paper.contents
            border.contentsRect = CGRect(x:sign < 0 ? 0 : 0.998,y:0,width:0.002,height:1)
        }
        // Extend only the top background on narrow portrait displays.
        let margin = max(0,height-540*s)
        let top = put("sky",mid,margin/2,width,margin)
        top.contents = paper.contents
        top.contentsRect = CGRect(x:max(0,0.5-width/(1920*s)),y:0,width:min(1,width/(960*s)),height:0.002)
        let u = min(15,max(-15,Int(((motion.x-0.5)*33).rounded())))
        let v = min(9,max(-9,Int(((motion.y-0.5)*19.8).rounded())))
        let a = puff ? max(-1,min(1,(motion.x-0.5)*2.2)) : Double(u)/15
        let b = puff ? max(-1,min(1,(motion.y-0.5)*2.2)) : Double(v)/9
        if id == 14 {
            bear(SipPose(motion.time,a,b,motion.smile),mid,base,s)
            return
        }
        if puff {
            plush(PuffPose(motion.time,a,b,motion.smile),mid,base,s,a,b)
            return
        }
        updatePose(295+u+31*v,mid,base,s)
        let tilt = (id == 10 ? -0.051 : 0.054)-0.07*a
        let pitch = b*(0.211), yaw = a*(0.435)
        func project(_ x:Double,_ y:Double,_ z:Double) -> CGPoint {
            let xx = x*cos(tilt)-y*sin(tilt), yy = x*sin(tilt)+y*cos(tilt)
            let h = id == 10 ? 0.37 : 0.315
            let dx = xx*cos(yaw)+(z*cos(pitch)+yy*sin(pitch))*sin(yaw)
            let dy = yy*cos(pitch)-z*sin(pitch)+h
            return CGPoint(x:mid+96*s*dx,y:base-96*s*dy)
        }
        let happy = motion.smile, lid = motion.blink
        for sign in [-1.0,1.0] {
            let key = sign > 0 ? "R" : "L"
            let q = project(sign*(0.446),-0.094,0.967)
            let r = (23.4)*s
            let w = r*(1-0.08*abs(a)-0.06*sign*a)
            let ry = r*(1.118-0.156*happy)
            let h = max(1.5*s,ry*(1-lid))
            if id == 20 {
                let lash = CGMutablePath()
                let y = q.y+ry*(0.31*lid-0.57*(1-lid))
                lash.move(to:CGPoint(x:q.x+sign*0.68*w,y:y))
                lash.addQuadCurve(to:CGPoint(x:q.x+sign*1.14*w,y:y-3*s),
                                  control:CGPoint(x:q.x+sign*1.01*w,y:y+4*s))
                stroke("lash\(key)",lash,0x54283a,2.4*s)
                nodes["lash\(key)"]?.isHidden = lid>0.82
            }
            let eye = disc("eye\(key)",q.x,q.y+ry*0.31*lid,2*w,2*h,lid>0.91 ? 0x502537 : 0xfff9f2)
            eye.masksToBounds = true
            let dx = w + r*(motion.eyeX*(0.235)+0.084*a)-sign*1.3*s
            let dy = h + r*(motion.eyeY*(0.213)+0.076*b)
            let iris = disc("iris\(key)",dx,dy,r*1.608,r*1.696,0x512638,parent:eye)
            iris.isHidden = lid>0.91
            disc("ring\(key)",0.804*r,0.99*r,1.44*r,1.362*r,
                 id == 10 ? 0xc4773c : 0xad6582,parent:iris)
            disc("ink\(key)",0.804*r,0.848*r,r*(1.27+0.076*happy),r*(1.368+0.08*happy),0x151220,parent:iris)
            disc("shine\(key)",0.553*r,0.493*r,r*0.332,r*0.332,0xffffff,parent:iris)
            disc("pin\(key)",1.086*r,1.10*r,r*0.158,r*0.158,0xffefcf,parent:iris)
        }
        let q = project(0,-0.616,0.901)
        let span = (21+8*happy)*(0.94)*(1-0.09*abs(a))
        let theta = -tilt-0.035
        func mouth(_ x:Double,_ y:Double) -> CGPoint {
            CGPoint(x:q.x+s*(x*cos(theta)-y*sin(theta)),y:q.y+s*(x*sin(theta)+y*cos(theta)))
        }
        let curve = CGMutablePath()
        let left = mouth(-span,-4*happy), right = mouth(span,-4*happy-2)
        curve.move(to:left)
        curve.addCurve(to:right,control1:mouth(-11,11),control2:mouth(10,11))
        let lip = CGMutablePath()
        lip.addPath(curve)
        let depth = 11+15*happy
        lip.addCurve(to:left,control1:mouth(16,depth),control2:mouth(-16,depth))
        lip.closeSubpath()
        stroke("lip",lip,0x773040,1.3*s)
        let fill = nodes["lip"] as? CAShapeLayer
        fill?.fillColor = color(0x773040)
        fill?.opacity = Float(min(1,happy*4))
        let tongue = CGMutablePath()
        tongue.move(to:mouth(-10,14))
        tongue.addQuadCurve(to:mouth(10,14),control:mouth(0,10))
        tongue.addQuadCurve(to:mouth(-10,14),control:mouth(0,19))
        stroke("tongue",tongue,0xff94a0,s)
        (nodes["tongue"] as? CAShapeLayer)?.fillColor = color(0xff94a0)
        nodes["tongue"]?.opacity = Float(max(0,(happy-0.84)*6))
        stroke("smile",curve,0x7f3432,3.8*s)
    }
    func kitten() {
        let s = min(width/890,height/690), m = motion
        let x = m.cat*width, floor = height*0.85, n = m.nap
        let gait = sin(m.step), breath = sin(m.time*2.1)
        let activity = abs(m.ball-m.cat)>0.124 ? 1.0 : 0.0
        disc("shade",x,floor,335*s,27*s,0x220c07,0.29)
        put("tail",x-164*s,floor-53*s,261*s,94*s,"cat4.png",sin(m.time*1.9)*0.12)
        for i in 0...3 {
            let side = i%2 == 0 ? -1.0 : 1.0
            let step = side*gait*(i>1 ? 1 : -1)*activity
            let px = x+(side*(i>1 ? 50.0 : 85.0)+18*step)*s
            let h = (177-65*n)*s
            put("foot\(i)",px,floor-h/2-max(0,step)*s*19,79*s,h,i%2 == 0 ? "cat2.png" : "cat3.png",0.2*step)
            if i == 1 {
                put("body",x,floor-s*(131-60*n+breath*2),256*s,(220-77*n)*s,"cat1.png")
            }
        }
        let headX = x+s*(m.eyeX*20+40*n)
        let headY = floor-s*(315-175*n+breath*3+m.pet*12)
        let tilt = 0.09*m.eyeX+0.16*m.pet*sin(m.time*4)+n*0.12
        let head = put("head",headX,headY,334*s,281*s,"cat0.png",tilt)
        for j in 0...1 {
            let a = (j == 0 ? 123.0 : 222.0)*s
            let lid = max(n,max(m.blink,m.pet*0.9))
            let patch = disc("lid\(j)",a,145*s,51*s,33*s,0xb2a39f,min(1,lid*1.5),parent:head)
            patch.opacity = Float(lid)
            disc("sleep\(j)",a,147*s,39*s,4*s,0x392935,lid,parent:head)
        }
        let bx = width*m.ball, by = floor-(36*s+m.high*height)
        disc("ballShadow",bx,floor,80*s,11*s,0x441d13,0.3)
        put("ball",bx,by,86*s,86*s,"wool.png",m.ball*width/(40*s))
    }

    // Reflect the lifted triangle across the crease. It remains a separate
    // layer, so the reverse weave can move outside the original rectangle.
    func rug(_ p: Profile) {
        let w = min(width,height*680/436)*p.zoom, h = w*436/680
        let x = (width-w)*p.rugX, y = (height-h)*p.rugY
        let texture = "rug\(p.style).jpg"
        let front = put("rug",x+w/2,y+h/2,w,h,texture)
        let back = put("reverse",x+w/2,y+h/2,w,h,texture)
        let d = motion.fold*0.88
        let a = CGPoint(x:w*(1-d),y:h), b = CGPoint(x:w,y:h*(1-d))
        func mask(_ points:[CGPoint], _ layer:CALayer) {
            let path = CGMutablePath()
            path.addLines(between:points); path.closeSubpath()
            let clip = (layer.mask as? CAShapeLayer) ?? CAShapeLayer()
            clip.frame = layer.bounds; clip.path = path; layer.mask = clip
        }
        mask([.zero,CGPoint(x:w,y:0),b,a,CGPoint(x:0,y:h)],front)
        mask([a,b,CGPoint(x:w,y:h)],back)
        back.isHidden = d < 0.002
        let lining = put("lining",w/2,h/2,w,h,parent:back)
        lining.backgroundColor = color(0x27182c,0.36)
        let angle = -atan2(h,w)
        let c = cos(2*angle), z = sin(2*angle)
        let dx = w/2-a.x, dy = h/2-a.y
        back.position = CGPoint(x:x+a.x+c*dx+z*dy,y:y+a.y+z*dx-c*dy)
        back.setAffineTransform(CGAffineTransform(a:c,b:z,c:z,d:-c,tx:0,ty:0))
    }
}
