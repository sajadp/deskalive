import AppKit
import QuartzCore

// Keep the same low body pivot and cushion-local wrist anchors as PuffRig.At.
// All lengths are in the 960 x 540 design space, never Retina pixels.
struct PuffPose {
    let x,y,headX,headY,tilt,heartX,heartY,scale,roll: Double
    init(_ time: Double,_ u: Double,_ v: Double,_ smile: Double) {
        let breath = sin(time*1.93)
        let t = time.truncatingRemainder(dividingBy:1.38)
        let a = (t-0.32)*10.8, b = (t-0.56)*12.2
        let beat = exp(-a*a)+0.46*exp(-b*b)
        x = 3*u; y = 2.5*breath
        headX = 5*u; headY = y+v*4+smile*2
        tilt = (2.6*u-1.5*smile) * Double.pi / 180
        heartX = -14+6*u; heartY = 106+y*1.2-4*smile-2.7*beat
        scale = 1.018+0.042*beat+0.006*breath
        roll = (-9+u*2.7+0.83*breath) * Double.pi / 180
    }
    func wrist(_ side: Double) -> CGPoint {
        let u = side*(side>0 ? 104.0 : 148.0)*scale
        let v = (side>0 ? 91.0 : 28.0)*scale
        return CGPoint(x:heartX+u*cos(roll)-v*sin(roll),y:heartY+u*sin(roll)+v*cos(roll))
    }
}
extension Canvas {
    func plush(_ p: PuffPose, _ mid: Double, _ base: Double, _ s: Double, _ u:Double, _ v:Double) {
        func bone(_ key:String,_ index:Int,_ x:Double,_ y:Double,_ angle:Double,_ sx:Double,_ sy:Double) {
            let node = item(key)
            if node.contents == nil {
                guard let image = pose?.frame(index) else {return}
                node.contents = image
            }
            guard let image = node.contents else {return}
            let tile = image as! CGImage
            node.bounds = CGRect(x:0,y:0,width:Double(tile.width)*s/2,height:Double(tile.height)*s/2)
            node.position = CGPoint(x:mid+x*s,y:base+y*s)
            node.setAffineTransform(CGAffineTransform(rotationAngle:angle).scaledBy(x:sx,y:sy))
        }
        bone("fur",1,p.x,87+p.y,p.tilt,1,1)
        bone("heart",3,p.heartX,p.heartY,p.roll,p.scale,p.scale)
        for side in [-1.0,1.0] {
            let wrist = p.wrist(side)
            let reach = abs(p.x+side*221-wrist.x)
            let length = max(0.87,min(1.05,0.95+(reach-76)*0.002))
            let angle = p.roll*0.34+(side<0 ? 12.0 : -9.0) * Double.pi / 180
            bone("paw\(side)",side<0 ? 4 : 2,wrist.x,wrist.y,angle,side*length,0.92)
        }
        func face(_ x:Double,_ y:Double) -> CGPoint {
            let xx = u*18+x, yy = v*13+y-4
            let dx = p.headX+xx*cos(p.tilt)-yy*sin(p.tilt)
            let dy = p.headY-78+xx*sin(p.tilt)+yy*cos(p.tilt)
            return CGPoint(x:mid+dx*s,y:base+dy*s)
        }
        let smile = motion.smile
        for sign in [-1.0,1.0] {
            let key = sign>0 ? "R" : "L"
            let q = face(sign*24.5,-sign*3.1)
            let radius = sign<0 ? 22.0 : 23.6
            let r = radius*s, h = max(1.7*s,(radius+1.4-smile*2.7)*(1-motion.blink)*s)
            disc("pink\(key)",q.x+sign*s*27,q.y+18*s,45*s,19*s,0xf981a0,0.17+0.13*smile)
            let brow = CGMutablePath()
            brow.move(to:face(sign*29.5,-28))
            brow.addQuadCurve(to:face(sign*45.5,-30),control:face(37*sign,-38-smile*3))
            stroke("brow\(key)",brow,0xd69852,5.3*s)
            let eye = disc("eye\(key)",q.x,q.y,r*2,h*2,h<2*s ? 0x443650 : 0xfffcfa)
            eye.masksToBounds = true
            let dx = r+s*(motion.eyeX*6.8-sign*3.6), dy = h+s*(motion.eyeY*6+0.5)
            let pupil = disc("pupil\(key)",dx,dy,27.8*s,28.8*s,0x120f20,parent:eye)
            pupil.isHidden = h<2*s
            disc("shine\(key)",10*s,8*s,4.6*s,4.8*s,0xfff8fa,parent:pupil)
        }
        let mouth = CGMutablePath()
        let y = 35-smile*2
        mouth.move(to:face(-10,y))
        mouth.addCurve(to:face(15+smile*4,y-4),control1:face(-4,y+2),control2:face(7,y+1))
        mouth.addCurve(to:face(-10,y),control1:face(10,y+13+smile*4),control2:face(-5,y+16+smile*4))
        let lips = item("mouth",shape:true) as! CAShapeLayer
        lips.anchorPoint = .zero; lips.position = .zero; lips.bounds = layer.bounds
        lips.path = mouth; lips.fillColor = color(0x633246)
        let clip = (lips.mask as? CAShapeLayer) ?? CAShapeLayer()
        clip.frame = lips.bounds; clip.path = mouth; lips.mask = clip
        let tongue = face(3,y+12+smile*3), tooth = face(-2,y)
        disc("tongue",tongue.x,tongue.y,18*s,12*s,0xff94a4,parent:lips)
        disc("tooth",tooth.x,tooth.y,7.6*s,10.8*s,0xfff8ea,parent:lips)
    }
}
