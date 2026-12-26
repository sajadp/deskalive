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
        heartX = -14+6*u; heartY = 97+y*1.2-4*smile-2.7*beat
        scale = 1.018+0.042*beat+0.006*breath
        roll = (-12+u*2.7+0.83*breath) * Double.pi / 180
    }
    func wrist(_ side: Double) -> CGPoint {
        let u = side*(side>0 ? 147.0 : 134.0)*scale
        let v = (side>0 ? 109.0 : 88.0)*scale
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
            let length = max(0.79,min(0.935,reach/106+0.1))
            let angle = p.roll*0.34+(side<0 ? -3.0 : 7.0) * Double.pi / 180
            bone("paw\(side)",side<0 ? 4 : 2,wrist.x,wrist.y,angle,side*length,0.94)
        }
        func face(_ x:Double,_ y:Double) -> CGPoint {
            let xx = u*16+x, yy = v*12+y-1
            let dx = p.headX+xx*cos(p.tilt)-yy*sin(p.tilt)
            let dy = p.headY-78+xx*sin(p.tilt)+yy*cos(p.tilt)
            return CGPoint(x:mid+dx*s,y:base+dy*s)
        }
        let smile = motion.smile
        for sign in [-1.0,1.0] {
            let key = sign>0 ? "R" : "L"
            let q = face(sign*25.4,sign*0.8)
            let r = 22.3*s, h = max(1.7*s,(22.4-smile*1.6)*(1-motion.blink)*s)
            disc("pink\(key)",q.x+sign*s*27,q.y+18*s,45*s,19*s,0xf981a0,0.17+0.13*smile)
            let brow = CGMutablePath()
            brow.move(to:face(sign*31.4,-27))
            brow.addQuadCurve(to:face(sign*48.4,-26),control:face(40*sign,-35-smile*2))
            stroke("brow\(key)",brow,0xcf9259,4.7*s)
            let eye = disc("eye\(key)",q.x,q.y,r*2,h*2,h<2*s ? 0x443650 : 0xfffcfa)
            eye.masksToBounds = true
            let dx = r+s*(motion.eyeX*6.2-sign*2.7), dy = h+s*(motion.eyeY*5.7-0.6)
            let pupil = disc("pupil\(key)",dx,dy,30.4*s,31.5*s,0x120f20,parent:eye)
            pupil.isHidden = h<2*s
            disc("shine\(key)",11*s,10*s,5.4*s,5.8*s,0xfff8fa,parent:pupil)
        }
        let mouth = CGMutablePath()
        let y = 31-smile*2
        mouth.move(to:face(9,y))
        mouth.addCurve(to:face(30,y-4-smile*3),control1:face(14,y+5+3*smile),control2:face(25,y+3))
        stroke("smile",mouth,0xb6734d,5.5*s)
    }
}
