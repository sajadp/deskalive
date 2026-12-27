import AppKit
import QuartzCore

struct SipPose {
    var lean, breath, cupX, cupY, twist: Double
    init(_ time: Double,_ x: Double,_ y: Double,_ pause: Double) {
        let t = time.truncatingRemainder(dividingBy:5.8)
        let a = (t-1.6)*2.1, b = (t-2.22)*3.1
        let sip = (exp(-a*a)+0.57*exp(-b*b))*(0.5+0.5*pause)
        let wave = sin(time*1.83)
        lean = 3.45*x-0.74*sip+0.18*wave
        breath = 12*y+3*wave-4*sip
        cupX = -8*x+4*sip
        cupY = 3*wave-22*sip-6*y
        twist = (-1.3*x-3*sip)*Double.pi/180
    }
}
extension Canvas {
    func bear(_ p:SipPose,_ mid:Double,_ base:Double,_ scale:Double) {
        let unit = scale*0.308
        let torso = item("bear")
        torso.anchorPoint = .zero
        torso.position = CGPoint(x:mid,y:base+270*scale)
        torso.bounds = CGRect(x:395,y:1314,width:960,height:1378)
        torso.setAffineTransform(CGAffineTransform(a:unit,b:0,c:-p.lean*Double.pi/180*unit,d:(1-p.breath/1314)*unit,tx:0,ty:0))
        func art(_ n:Int,_ parent:CALayer,_ x:Double,_ y:Double) -> CALayer {
            let node = item("bear-\(n)",parent)
            if node.contents == nil, let frame = pose?.frame(n) {
                node.contents = frame
                node.bounds = CGRect(x:0,y:0,width:frame.width,height:frame.height)
            }
            node.position = CGPoint(x:x,y:y)
            return node
        }
        _ = art(1,torso,480,689)
        let open = max(0.052,1-motion.blink)
        for n in 0...1 {
            let eye = art(3+2*n,torso,n == 0 ? 318 : 403,n == 0 ? 447 : 431)
            eye.setAffineTransform(CGAffineTransform(scaleX:1,y:open))
            let mask = put("iris-\(n)",47,48,74,82,parent:eye)
            mask.masksToBounds = true
            mask.cornerRadius = 37
            let dx = motion.eyeX*13+(n == 0 ? 6.0 : -3.0)
            let iris = art(4+2*n,mask,37+dx,41+motion.eyeY*14)
            iris.setAffineTransform(CGAffineTransform(scaleX:1,y:1/max(0.13,open)))
            iris.isHidden = open < 0.06
        }
        let x = p.cupX, y = p.cupY
        for (i,pigment) in [0x642c12,0xb45820,0xd87933,0xea924e,0xffbb77].enumerated() {
            let d = [0.0,0,-1,-3,-4][i]
            let tube = item("straw-\(i)",torso,shape:true) as! CAShapeLayer
            let path = CGMutablePath()
            path.move(to:CGPoint(x:323+d,y:772))
            path.addCurve(to:CGPoint(x:298+d+x,y:895+y),control1:CGPoint(x:311+d,y:805),control2:CGPoint(x:301+d+x,y:850+y))
            tube.anchorPoint = .zero
            tube.bounds = CGRect(x:0,y:0,width:960,height:1378)
            tube.position = .zero
            tube.fillColor = nil
            tube.path = path
            tube.strokeColor = color(pigment)
            tube.lineWidth = [20.0,17,13,7,2][i]
            tube.lineCap = .round
        }
        let paw = art(2,torso,298+x,895+y)
        paw.anchorPoint = CGPoint(x:0.72,y:0.0625)
        paw.setAffineTransform(CGAffineTransform(rotationAngle:p.twist))
        let top = 42.0 + 177*pal.level
        let rim = 82.0 - 20*pal.level
        let empty = item("juice",paw,shape:true) as! CAShapeLayer
        let mask = CGMutablePath()
        mask.move(to:CGPoint(x:282,y:67))
        mask.addLine(to:CGPoint(x:368,y:67))
        mask.addLine(to:CGPoint(x:288+rim,y:25+top))
        mask.addLine(to:CGPoint(x:282,y:25+top))
        mask.closeSubpath()
        empty.anchorPoint = .zero;empty.position = .zero
        empty.path = mask;empty.fillColor = color(0xf4be87,0.6)
        let h=top+25, wave = sin(motion.time*5)*5
        palLine("liquid",paw,CGPoint(x:284,y:h),CGPoint(x:310,y:h+wave),CGPoint(x:340,y:h-wave),CGPoint(x:288+rim,y:h),4,0xffcd79,0.74)
        for i in 0..<3 {
            let z=(motion.time*1.83+Double(i)/3).truncatingRemainder(dividingBy:1)
            let x=298+(1-z)*p.cupX+24*z*z
            let y=882-102*z+(1-z)*p.cupY
            disc("bubble\(i)",x,y,6,14,0xffedac,pal.drink*0.57,parent:torso)
        }
    }
}
