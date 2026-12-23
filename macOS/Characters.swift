import AppKit
import QuartzCore

extension Canvas {
    func face() {
        let puff = id == 13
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
        let u = min(15,max(-15,Int(((motion.x-0.5)*33).rounded())))
        let v = min(9,max(-9,Int(((motion.y-0.5)*19.8).rounded())))
        let a = puff ? 0 : Double(u)/15, b = puff ? 0 : Double(v)/9
        if !puff { updatePose(295+u+31*v,mid,base,s) }
        let tilt = (puff ? 0.075 : id == 10 ? -0.067 : 0.073)-0.081*a
        let pitch = b*0.235, yaw = a*0.48
        func project(_ x:Double,_ y:Double,_ z:Double) -> CGPoint {
            let xx = x*cos(tilt)-y*sin(tilt), yy = x*sin(tilt)+y*cos(tilt)
            let h = puff ? 0.84 : id == 10 ? 0.32 : 0.07
            let dx = xx*cos(yaw)+(z*cos(pitch)+yy*sin(pitch))*sin(yaw)
            let dy = yy*cos(pitch)-z*sin(pitch)+h
            return CGPoint(x:mid+96*s*dx,y:base-96*s*dy)
        }
        for sign in [-1.0,1.0] {
            let q = project(sign*(puff ? 0.32 : 0.365),puff ? 0.002 : 0.042,puff ? 1.02 : 0.898)
            let r = (puff ? 29.0 : 24.0)*s
            let h = max(1.5*s,r*1.1*(1-motion.blink))
            let eye = disc("eye\(sign)",q.x,q.y,r*2,h*2,0xfff9ee)
            eye.masksToBounds = true
            let dx = r*(1+motion.eyeX*0.32+a*0.12)
            let dy = h+r*(motion.eyeY*0.29+b*0.10)
            disc("iris\(sign)",dx,dy,r*1.36,r*1.46,puff ? 0x514069 : 0x6d382d,parent:eye)
            disc("ink\(sign)",dx,dy,r*1.15,r*1.28,0x151421,parent:eye)
            disc("shine\(sign)",dx-r*0.24,dy-r*0.32,r*0.28,r*0.28,0xffffff,parent:eye)
            disc("pin\(sign)",dx+r*0.22,dy+r*0.19,r*0.12,r*0.12,0xffffff,parent:eye)
            disc("blush\(sign)",q.x+sign*r*0.68,q.y+r*1.42,r*1.25,r*0.48,0xff7182,motion.smile*0.33)
        }
        let q = project(0,puff ? -0.475 : -0.52,puff ? 1.05 : 0.9)
        let w = (puff ? 19.0 : 23.0)*s*(1+motion.smile*0.35)
        let rise = s*6*motion.smile
        let curve = CGMutablePath()
        curve.move(to:CGPoint(x:q.x-w,y:q.y-rise))
        curve.addQuadCurve(to:CGPoint(x:q.x+w,y:q.y-rise-1),control:CGPoint(x:q.x,y:q.y+16*s))
        stroke("smile",curve,puff ? 0x693b57 : 0x893b2c,4*s)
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
        let ball = disc("ball",bx,by,80*s,80*s,0xb42e62)
        ball.masksToBounds = true
        ball.setAffineTransform(CGAffineTransform(rotationAngle:m.ball*width/(40*s)))
        for i in 0...8 {
            let strip = put("wool\(i)",Double(i)*10*s,39*s,4*s,120*s,nil,0.55,parent:ball)
            strip.backgroundColor = color(0xff8aaa,0.86)
        }
        disc("gleam",26*s,21*s,30*s,15*s,0xffcdbb,0.48,parent:ball)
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
