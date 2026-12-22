using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

// A jointed pose with a separate physical ball. Pre-size the fur textures once
// for this display. Only the moving bounds are copied back to the wallpaper.
struct PetPose {
 public float X,Y,Nap,Grip,Walk;
 public int Side;
 public ClimbRig Rig;
 public float GroundOffset{get{return (14+23*Nap)*(1-Grip);}}
 public static float Ease(float t){
  t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);
 }
 // Anchor at the paws, in physical screen pixels. Use a constant character
 // scale on the desktop plane. A jump is ballistic; the climb alternates paws.
 public static PetPose At(Rectangle area,Rectangle window,int side,float t,float unit){
  float home=area.Left+area.Width*.68f;
  return At(area,window,side,t,unit,home,home,0);
 }
 internal static float TopTime(Rectangle area,Rectangle window,float unit){
  float foot=Math.Min(area.Bottom-78*unit,window.Bottom-28*unit);
  int steps=Math.Max(3,(int)Math.Ceiling(((foot-window.Top)/unit-295)/95));
  return 4.03f+Math.Max(1.35f,steps*.295f);
 }
 internal static PetPose At(Rectangle area,Rectangle window,int side,float t,float unit,float home,float landing,float stay){
  float floor=area.Bottom;
  var p=new PetPose{X=home,Y=floor,Side=side};
  if(window.IsEmpty){p.Nap=Ease((t-4)/2)*(1-Ease(t-43));return p;}
  float edge=side==1?window.Left:window.Right;
  float ledge=edge+side*224*unit;
  float foot=Math.Min(floor-78*unit,window.Bottom-28*unit);
  float height=Math.Max(0,(foot-window.Top)/unit-295);
  // Work in the cat's own coordinates. Each step gains at most 95 units.
  int steps=Math.Max(3,(int)Math.Ceiling(height/95));
  float pitch=height/steps;
  float duration=TopTime(area,window,unit)-4.03f;
  float approach=Ease(t/3),takeoff=Ease((t-2.75f)/.25f);
  float jump=Math.Max(0,Math.Min(1,(t-3)/.66f));
  float latch=Ease((jump-.51f)/.49f);
  float settle=Ease((t-3.66f)/.32f);
  float phase=steps*Math.Max(0,Math.Min(1,(t-4.03f)/duration));
  float tick=phase-(float)Math.Floor(phase);
  // Push off, transfer weight, then release the trailing paw.
  float gain=(float)Math.Floor(phase)+.18f*tick+.82f*Ease((tick-.10f)/.85f);
  float atTop=4.03f+duration;
  float hang=Ease((t-atTop)/.24f);
  float haul=Ease((t-atTop-.20f)/.78f);
  float cross=Ease((t-atTop-.40f)/.79f);
  float pulse=(float)Math.Sin(Math.PI*tick);
  float press=pulse*(1-hang);
  float gap=150-23*press+14*(float)Math.Sin(Math.PI*settle)-21*hang;
  float wall=edge-side*gap*unit;
  float crouch=takeoff*(1-jump);
  float bounce=(float)Math.Sin(Math.PI*settle)*30;
  float vertical=gain*pitch-bounce;
  float strideHeight=foot-unit*vertical;
  p.X=home+(wall-side*108*unit-home)*approach+side*108*unit*jump+(ledge-wall)*cross;
  p.Walk=t<3?Math.Sign(wall-home)*150*(float)Math.Sin(Math.PI*t/3):0;
  p.Y=floor+(foot-floor)*jump*(2-jump)-unit*132*jump*(1-jump)-unit*vertical;
  p.Y+=(window.Top-strideHeight)*haul-82*unit*(float)Math.Sin(Math.PI*cross);
  p.Grip=latch*(1-Ease((t-atTop-.61f)/.56f));
  p.Rig=new ClimbRig{Phase=phase,Pitch=pitch,Gain=vertical,Press=press,
   Edge=(edge-p.X)*side/unit,Top=(window.Top-p.Y)/unit,Hang=hang,Haul=haul,
   Air=4*jump*(1-jump),Crouch=crouch,Lean=side};
  float down=atTop+3.6f+stay;
  if(t>=down){
   float f=Math.Min(1,(t-down)/1.12f);
   p.X=ledge+(landing-ledge)*Ease(f);
   p.Y=window.Top+(floor-window.Top)*f*f-360*unit*f*(1-f);
   p.Rig=new ClimbRig{Air=4*f*(1-f),Crouch=(float)Math.Sin(Math.PI*Ease((t-down-1.12f)/.36f)),Lean=-side};
   p.Nap=Ease((t-down-3)/2)*(1-Ease(t-43));
  }
  return p;
 }
}
struct ClimbRig {
 public float Phase,Pitch,Gain,Edge,Top,Press,Hang,Haul,Air,Crouch,Wash,Tap;
 public int Lean;
 static float Smooth(float t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
 // The anchor stays fixed in window space throughout the support interval.
 // A paired diagonal paw swings forward only when the other carries the load.
 public PointF Contact(int leg,out float swing){
  bool front=leg>=2;
  float q=Phase+(front?0:.21f)+((leg==0||leg==3)?1:0);
  float cycle=(float)Math.Floor(q/2)*2;
  float f=Smooth((q-cycle-1.03f)/.90f);
  swing=(float)Math.Sin(Math.PI*f);
  float anchor=cycle+2*f-((leg==0||leg==3)?1:0);
  float y=(front?-282:-57)+Gain-anchor*Pitch;
  float x=Edge+6-swing*(front?52:40);
  if(front){
   float latch=Hang*(1-Smooth((Haul-.52f)/.48f));
   y+=(Top-5-y)*latch;x+=latch*22;
  }
  return new PointF(x,y);
 }
}
sealed class Kitten:IDisposable {
 readonly Bitmap face,torso,tail,left,right,yarn;
 readonly float u,cx,ground,reach;
 readonly Rectangle viewport;
 Rectangle last;
 public float SleepAfter=8.5f;
 float age,x=177,y=-35,vx=-84,vy,spin,gaze,lift,swat,quiet,wait,blinkAt=3.1f,lean,delay;
 int side=1;
 Point previous;
 public int Hits{get;private set;}
 public PointF BallPosition{get{return new PointF(cx+x*u,ground+y*u);}}
 public Kitten(Size size,float scale=1){
  viewport=new Rectangle(Point.Empty,size);
  u=scale*Math.Max(.15f,Math.Min(1.8f,Math.Min(size.Width/800f,size.Height/766f)));
  cx=size.Width*.5f;ground=size.Height*.82f;
  reach=Math.Min(420,size.Width*.45f/u);
  using(var stream=typeof(Kitten).Assembly.GetManifestResourceStream("kitten"))
  using(var atlas=Image.FromStream(stream)){
   face=Slice(atlas,new Rectangle(10,9,798,672),334,281);
   torso=Slice(atlas,new Rectangle(824,13,693,595),256,220);
   left=Slice(atlas,new Rectangle(923,612,224,403),79,183);
   right=Slice(atlas,new Rectangle(1180,612,223,403),79,183);
   tail=Slice(atlas,new Rectangle(19,683,794,329),261,94);
  }
  yarn=MakeBall();
 }
 Bitmap Blank(int w,int h){return new Bitmap(Math.Max(1,(int)Math.Round(w*u)),Math.Max(1,(int)Math.Round(h*u)),PixelFormat.Format32bppPArgb);}
 Bitmap Slice(Image texture,Rectangle region,int w,int h){
  Bitmap img=Blank(w,h);
  using(var g=Graphics.FromImage(img)){
   g.InterpolationMode=InterpolationMode.HighQualityBicubic;
   g.DrawImage(texture,new Rectangle(Point.Empty,img.Size),region,GraphicsUnit.Pixel);
  }
  // Remove near-transparent edge noise in the atlas.
  Clean(img);return img;
 }
 static unsafe void Clean(Bitmap b){
  var data=b.LockBits(new Rectangle(Point.Empty,b.Size),ImageLockMode.ReadWrite,b.PixelFormat);
  try{for(int j=0;j<b.Height;j++){
   uint* p=(uint*)((byte*)data.Scan0+data.Stride*j);
   for(int i=0;i<b.Width;i++)if((p[i]>>24)<13)p[i]=0;
  }}finally{b.UnlockBits(data);}
 }
 Bitmap MakeBall(){
  var img=Blank(80,80);
  using(var g=Graphics.FromImage(img)){
   g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(u,u);g.TranslateTransform(40,40);
   using(var circle=new GraphicsPath()){
    circle.AddEllipse(-36,-36,72,72);
    using(var b=new PathGradientBrush(circle)){
     b.CenterPoint=new PointF(-14,-16);b.CenterColor=Color.FromArgb(255,154,121);
     b.SurroundColors=new[]{Color.FromArgb(144,31,55)};b.FocusScales=new PointF(.24f,.24f);g.FillPath(b,circle);
    }
    g.SetClip(circle);
    var rng=new Random(40);
    for(int set=0;set<5;set++){
     g.RotateTransform(set==0?-30:71);
     for(int i=0;i<(set==0?25:10);i++){
      int j=-35+i*3;
      using(var p=new Pen(Color.FromArgb(128,97,11,36),3.7f)){
       g.DrawBezier(p,-38,j+8,-16,j-5,17,j-6,38,j+6);
       p.Color=Color.FromArgb(255,220+rng.Next(33),69+rng.Next(33),87);p.Width=2.6f;
       g.DrawBezier(p,-38,j+8,-16,j-5,17,j-6,38,j+6);
       p.Color=Color.FromArgb(154,255,203,166);p.Width=.8f;
       g.DrawBezier(p,-38,j+7,-16,j-6,17,j-7,38,j+5);
      }
     }
    }
    using(var b=new LinearGradientBrush(new Point(-14,-31),new Point(10,32),Color.FromArgb(27,255,220,181),Color.FromArgb(157,76,0,33)))g.FillPath(b,circle);
   }
  }
  return img;
 }
 float walk,speed,stride,nap,happy,idle,stroke,petTime,blink,heldAge,sinceThrow=3,spinSpeed;
 bool grabbed;
 bool manualHold,manualRelease;
 float flickX,flickY;
 float ballStartX,ballStartY;
 bool petting;
 float headY=-275,headX;
 public bool Sleeping{get{return nap>.92f;}}
 public bool Purring{get{return happy>.1f;}}
 public float Position{get{return walk;}}
 public bool Carrying{get{return grabbed;}}
 public int Throws{get;private set;}
 public PointF Forehead{get{return new PointF(cx+headX*u,ground+(headY-45)*u);}}
 public void Toss(){
  Throw((x>0?-1:1)*590,-445);quiet=0;delay=0;
 }
 void Throw(float horizontal,float vertical){
  grabbed=false;heldAge=0;idle=0;wait=.79f;sinceThrow=0;
  vx=Clamp(horizontal,900);vy=Clamp(vertical,550);Throws++;
 }
 public void Hold(bool pressed){manualHold=pressed;manualRelease=!pressed;}
 static float Clamp(float v,float max){return Math.Max(-max,Math.Min(v,max));}
 static float Ease(float from,float to,float rate,float dt){return from+(to-from)*(1-(float)Math.Exp(-rate*dt));}
 void Gesture(Point mouse,float elapsed){
  float mx=(mouse.X-cx)/u,my=(mouse.Y-ground)/u;
  float dx=(mouse.X-previous.X)/u,dy=(mouse.Y-previous.Y)/u;
  bool moved=mouse!=previous;
  quiet=moved?0:quiet+elapsed;
  float dist=(float)Math.Sqrt(dx*dx+dy*dy);
  bool onHead=Math.Abs(mx-headX)<136&&Math.Abs(my-headY)<113;
  bool onBall=Math.Abs(x-mx)<62&&Math.Abs(y-my)<66;
  bool meaningful=onHead||onBall||my>-145&&my<120;
  if(moved&&(meaningful||nap<.12f))idle=0;
  if(moved&&onHead&&!grabbed&&dist<100){
   petTime=.65f;stroke=Math.Min(1,stroke+dist*.013f);
  }
  petting=onHead&&petTime>0&&stroke>.18f;
  if(!grabbed&&onBall&&(manualHold||quiet>.29f&&quiet<.9f&&Math.Abs(vx)<72||moved&&dist<190&&dist>7&&sinceThrow>.58f&&Math.Abs(vx)<220)){
   grabbed=true;heldAge=0;ballStartX=mx;ballStartY=my;idle=0;
  }
  if(grabbed){
   heldAge+=elapsed;
   float rate=1/Math.Max(.016f,elapsed);
   if(moved){flickX=Clamp(dx*rate,1050);flickY=Clamp(dy*rate,610);}
   x=Clamp(mx,reach);y=Math.Max(-ground/u+46,Math.Min(-29,my));vx=vy=0;
   float travel=Math.Abs(mx-ballStartX)+Math.Abs(my-ballStartY);
   if(manualRelease||!manualHold&&(travel>44&&dist*rate>430||heldAge>1.6f||travel>15&&quiet>.2f)){
    if(Math.Abs(flickX)<85||quiet>.26f)Throw((x>walk?-1:1)*410,-319);
    else Throw(flickX,Math.Min(-211,flickY-170));
    flickX=flickY=0;
   }
  }
  manualRelease=false;previous=mouse;
 }
 void Simulate(Point mouse,float dt){
  age+=dt;idle+=dt;wait-=dt;petTime-=dt;sinceThrow+=dt;swat=Math.Max(0,swat-dt);
  float mx=(mouse.X-cx)/u,my=(mouse.Y-ground)/u;
  if(petTime<0)stroke=0;
  happy=Ease(happy,petting?1:0,petting?7:2.5f,dt);
  nap=Ease(nap,idle>SleepAfter&&!grabbed?1:0,idle>SleepAfter?2.5f:5,dt);
  if(!grabbed){
   // Put the yarn beside the paws before curling up. A stationary ball
   // directly below the chin would obscure the sleeping face.
   if(idle>=5.8f&&idle-dt<5.8f&&Math.Abs(x-walk-55)<137){
    side=x<walk+55||walk+212>reach?-1:1;
    swat=.52f;vx=(walk+(side==1?207:-104)-x)*4.8f;vy=-143;
   }
   if(wait<=0&&idle<4.7f&&nap<.3f&&happy<.25f){
    float goal=quiet>1.2f?walk:Clamp(mx,reach);
    vx+=Clamp((goal-x)*9-vx*4.8f,1080)*dt;
   }else vx*=Math.Max(0,1-dt*(idle>4.7f||petting?5:1.05f));
   x+=vx*dt;spinSpeed=Ease(spinSpeed,vx,12,dt);spin+=spinSpeed*dt*1.59f;
   if(Math.Abs(x)>reach){x=Clamp(x,reach);vx*=-.65f;}
   vy+=dt*1090;y+=dt*vy;
   if(y>=-29){y=-29;vy=vy>92?-vy*.43f:0;}
   if(wait<=0&&idle<4.5f&&Math.Abs(x-walk)<130&&y>-95&&nap<.24f&&happy<.25f){
    side=x<walk?-1:1;swat=.52f;vx=side*471;vy=-290;wait=1.05f;Hits++;
   }
  }
  float follow=x-walk;
  float margin=Math.Max(0,viewport.Width*.5f/u-209);
  float desired=idle<5.5f&&Math.Abs(follow)>151?Clamp(x-Math.Sign(follow)*107,margin):walk;
  if(idle>=5.5f&&idle<7.6f)desired=Clamp(walk,margin*.71f);
  speed=Ease(speed,nap>.1f||happy>.27f?0:Clamp((desired-walk)*3.9f,247),9,dt);
  float next=Clamp(walk+speed*dt,margin);
  stride=(stride+Math.Abs(next-walk)/126f)%1;walk=next;
  float focus=quiet<.7f&&!grabbed&&swat==0?.6f:0;
  gaze=Ease(gaze,Clamp(((x-walk)*(1-focus)+(mx-walk)*focus)/209,1),6.8f,dt);
  lift=Ease(lift,Clamp(((y*(1-focus)+my*focus)+170)/210,1),5.6f,dt);
  lean=Ease(lean,swat>0?side*22:0,9,dt);
  if(age>blinkAt+.28f)blinkAt=age+3.1f+.8f*(float)Math.Cos(age);
  blink=Math.Max(Math.Max(nap,happy),age>blinkAt?(float)Math.Sin((age-blinkAt)*Math.PI/.28):0);
 }
 static void Shade(Graphics g,float x,float y,float w,float h,int a){
  using(var path=new GraphicsPath()){
   path.AddEllipse(x-w,y-h,w*2,h*2);
   using(var b=new PathGradientBrush(path)){
    b.CenterColor=Color.FromArgb(a,36,13,24);b.SurroundColors=new[]{Color.FromArgb(0,36,13,24)};
    b.FocusScales=new PointF(.24f,.24f);g.FillPath(b,path);
   }
  }
 }
 // Source textures are pre-scaled, premultiplied alpha. A row advances by
 // fixed-point deltas, avoiding a GDI+ rotated image and two rotated clip
 // masks for every eye movement. Only sample within both locked bitmaps.
 unsafe void Pose(BitmapData dst,Bitmap tex,float px,float py,float angle=0,float pivotX=0,float pivotY=0,float zx=1,float zy=1){
  bool head=tex==face;
  double a=angle*Math.PI/180,cos=Math.Cos(a),sin=Math.Sin(a);
  double pw=(px+pivotX)*u+cx,ph=(py+pivotY)*u+ground;
  double ox=pivotX*u,oy=pivotY*u;
  int w=tex.Width,h=tex.Height;
  double mx=pw+(w*.5-ox)*cos*zx-(h*.5-oy)*sin*zy,my=ph+(h*.5-oy)*cos*zy+(w*.5-ox)*sin*zx;
  double rw=Math.Abs(cos)*w*.5*zx+Math.Abs(sin)*h*.5*zy+1,rh=Math.Abs(sin)*w*.5*zx+Math.Abs(cos)*h*.5*zy+1;
  int l=Math.Max(0,(int)(mx-rw)),r=Math.Min(dst.Width,(int)(mx+rw+1));
  int t=Math.Max(0,(int)(my-rh)),b=Math.Min(dst.Height,(int)(my+rh+1));
  int dx=(int)Math.Round(cos*65536/zx),dy=(int)Math.Round(-sin*65536/zy);
  int lx=(int)(123*u),rx=(int)(222*u),ey=(int)(150*u);
  int ix=(int)Math.Round(gaze*4.9f*u),iy=(int)Math.Round(lift*4*u);
  int ex=(int)(23*u),eh=(int)(43*u);
  var src=tex.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,tex.PixelFormat);
  try{
   for(int row=t;row<b;row++){
    uint* output=(uint*)((byte*)dst.Scan0+row*dst.Stride);
    int uu=(int)((ox+((l+.5-pw)*cos+(row+.5-ph)*sin)/zx)*65536);
    int vv=(int)((oy+(-(l+.5-pw)*sin+(row+.5-ph)*cos)/zy)*65536);
    for(int col=l;col<r;col++,uu+=dx,vv+=dy){
     int sx=uu>>16,sy=vv>>16;
     if((uint)sx>=w||(uint)sy>=h)continue;
     if(head&&sy>ey-eh&&sy<ey+eh){
      int offset=sx<(lx+rx)/2?sx-lx:sx-rx;
      int distance=offset*offset+(sy-ey)*(sy-ey)*14/10;
      if(blink>.01f&&Math.Abs(offset)<27*u){
       float amount=Math.Min(1,blink*1.08f)*Math.Min(1,(27*u-Math.Abs(offset))/(6*u));
       float split=ey+u*3-offset*offset*.009f/u;
       float gap=sy-split;
       float move=amount>.94f?1:Math.Min(1,Math.Abs(gap)/Math.Max(1,23*u*(1-amount)));
       sy+=(int)((gap>=0?1:-1)*move*amount*Math.Max(0,27*u-Math.Abs(gap)*.65f));
      }else if(distance<ex*ex){
       float k=Math.Min(1,2f*(1-distance/(float)(ex*ex)));
       sx-=(int)(ix*k);sy-=(int)(iy*k);
      }
      if((uint)sx>=w||(uint)sy>=h)continue;
     }
     uint fg=((uint*)((byte*)src.Scan0+sy*src.Stride))[sx];
     uint alpha=fg>>24;
     if(alpha==0)continue;
     if(alpha==255){output[col]=fg;continue;}
     uint bg=output[col],inv=256-alpha;
     const uint mask=0xff00ff;
     uint backgroundAlpha=bg>>24;
     uint opacity=backgroundAlpha==255?255:alpha+(backgroundAlpha*inv>>8);
     output[col]=(Math.Min(255u,opacity)<<24)| (fg+((((bg&mask)*inv)>>8)&mask)+((((bg&0xff00)*inv)>>8)&0xff00));
    }
   }
  }finally{tex.UnlockBits(src);}
 }
 void Transform(Graphics g){
  g.SmoothingMode=SmoothingMode.AntiAlias;g.TranslateTransform(cx,ground);g.ScaleTransform(u,u);
 }
 struct Leg {
  public float JointX,JointY,X,Y,Lift;
 }
 readonly Leg[] legs=new Leg[4];
 internal PointF Paw(int index){
  var leg=legs[index];return new PointF(cx+u*leg.X,ground+u*leg.Y);
 }
 // Plant each paw for just over half a stride. Its travel then cancels
 // the movement of the trunk. The short return stroke lifts in an arc.
 void Feet(float moving,float bob,float kick){
  float face=Clamp(speed/110,1)*(1-nap);
  for(int i=0;i<4;i++){
   bool back=i<2;
   int s=i%2==0?-1:1;
   float phase=(stride+(back?.39f:0)+(s==1?.5f:0))%1;
   float swing=Math.Max(0,(phase-.54f)/.46f);
   float arc=(float)Math.Sin(Math.PI*swing);arc*=arc;
   float sweep=(.27f-phase+swing*swing*(3-2*swing))*126*face;
   float bat=!back&&side==s?kick:0;
   float lift=arc*moving*(back?23:32)+bat*60;
   float root=back?s*66-face*12:s*39+lean*.44f+face*19;
   float target=back?s*106-face*23:s*43+face*17+lean*.35f;
   float joint=back?-130-moving*22:-187-moving*15;
   float sole=back?-7:13;
   var v=new Leg();
   v.JointX=walk+root*(1-nap)+(back?-86+s*46:46+s*37)*nap;
   v.JointY=(joint-bob)*(1-nap)+(back?-97:-108)*nap;
   v.X=walk+(target+sweep*(back?.78f:.69f)+s*bat*87)*(1-nap)+(back?-94+s*53:61+s*48)*nap;
   v.Y=sole*(1-nap)+(back?5:37)*nap-lift;v.Lift=lift;
   legs[i]=v;
  }
 }
 void DrawLeg(BitmapData dst,int i){
  Leg leg=legs[i];
  float dx=leg.X-leg.JointX,dy=leg.Y-leg.JointY;
  float angle=-(float)Math.Atan2(dx,dy)*57.29578f;
  float length=(float)Math.Sqrt(dx*dx+dy*dy);
  // Both foreleg textures have the shoulder at (39,18) and toe at y=173.
  var texture=(i&1)==0?left:right;
  float width=(i<2?1.24f:1.04f)+nap*.12f;
  if(companion&&length>178){
   // Telescope the upper segment only. Keep the paw at its natural scale.
   float start=(length-147)/length;
   Pose(dst,texture,leg.JointX-39,leg.JointY-18,angle,39,18,width,(length-80)/155);
   Pose(dst,texture,leg.JointX+dx*start-39,leg.JointY+dy*start-18,angle,39,18,width,147f/155);
  }else Pose(dst,texture,leg.JointX-39,leg.JointY-18,angle,39,18,width,Math.Max(.16f,length/155));
 }
 // Local anchors use the same pivot, rotation and scale as the torso.
 // The shoulder/hip lies inside the opaque fur, including mid-jump and during naps.
 void BindJoints(float centerX,float pivotY,float angle,float sx,float sy){
  double radians=angle*Math.PI/180;
  float c=(float)Math.Cos(radians),s=(float)Math.Sin(radians);
  for(int i=0;i<4;i++){
   bool front=i>=2;
   int side=i%2==0?-1:1;
   float localX=side*(front?34:48)*(1-.45f*climbing)+(front?28:4)*climbing;
   float localY=front?-136:-77;
   localX*=sx;localY*=sy;
   legs[i].JointX=centerX+localX*c-localY*s;
   legs[i].JointY=pivotY+localY*c+localX*s;
  }
 }
 internal Point PawPixel(int i,bool mirror){
  int px=(int)(cx+legs[i].X*u);
  return new Point(mirror?viewport.Width-1-px:px,(int)(ground+legs[i].Y*u));
 }
 internal ClimbRig Rig;
 bool companion;
 float climbing;
 int wallSide;
 public void Companion(Bitmap frame,float t,float rest,float grip,int side,float walkSpeed,PointF look){
  bool mirror=side<0;
  if(mirror){walkSpeed=-walkSpeed;look.X=-look.X;Rig.Lean=-Rig.Lean;side=1;}
  companion=true;age=t;nap=rest;climbing=grip;wallSide=side;
  speed=walkSpeed;stride=t*1.65f;
  gaze=Clamp(look.X,1)*(1-grip)+side*.72f*grip;lift=Clamp(look.Y,1)*(1-grip)-grip;
  blink=Math.Max(nap,(float)Math.Max(0,1-Math.Abs(t%4.1f-3.7f)*9));
  using(var g=Graphics.FromImage(frame))g.Clear(Color.Transparent);
  Paint(frame,null,viewport);
  if(mirror){frame.RotateFlip(RotateFlipType.RotateNoneFlipX);Rig.Lean=-Rig.Lean;}
 }
 void Paint(Bitmap frame,Bitmap land,Rectangle dirty){
  float breath=(float)Math.Sin(age*2.35)*2.3f;
  float kick=swat<=0?0:(float)Math.Sin(Math.Pow(1-swat/.52,.55)*Math.PI);
  float stand=1-nap;
  float walking=Math.Min(1,Math.Abs(speed)/110)*stand,swing=(float)Math.Sin(stride*2*Math.PI)*walking;
  float bob=6*Math.Abs(swing);
  Feet(walking,bob,kick);
  float tuck=Rig.Crouch*43+Rig.Air*18;
  float load=climbing*Rig.Press;
  float rock=climbing*(float)Math.Sin(Rig.Phase*Math.PI);
  for(int i=0;i<4&&companion;i++){
   bool front=i>=2;
   legs[i].Y-=Rig.Air*(front?57:39);
   if(i==3){
    legs[i].X+=Rig.Wash*23+Rig.Tap*111;
    legs[i].Y-=Rig.Wash*164+Rig.Tap*106;
    legs[i].Lift+=Rig.Wash*164+Rig.Tap*106;
   }
   if(climbing<=0)continue;
   float swingPaw;var toe=Rig.Contact(i,out swingPaw);
   legs[i].X+=(wallSide*Math.Max(-55,Math.Min(194,toe.X))-legs[i].X)*climbing;
   legs[i].Y+=(Math.Max(-397,Math.Min(57,toe.Y))-legs[i].Y)*climbing;
  }
  float bodyX=walk+lean*.24f-46*nap;
  float bodyY=-27+breath-bob-walking*29+nap*19+tuck*.19f;
  float tilt=wallSide*climbing*(13+4*rock);
  float sx=1+.15f*nap-.12f*climbing,sy=1-.34f*nap-.1f*walking+.18f*climbing-tuck*.004f;
  if(companion)BindJoints(bodyX,bodyY,tilt,sx,sy);
  headX=walk-wallSide*climbing*(36-11*load)+Rig.Lean*Rig.Air*21+(lean+gaze*24+happy*(float)Math.Sin(age*6)*7+Clamp(speed/6,27))*stand+nap*57;
  headY=tuck-18*load-8*rock+(-315+lift*15-bob-10*happy)*stand-128*nap+breath;
  headY+=Rig.Wash*(37+8*(float)Math.Sin(age*10))+Rig.Tap*11;
  float rotation=Rig.Wash*13-Rig.Tap*8+wallSide*climbing*(-13+rock*5)+(gaze*6+lean*.08f+swing*3+happy*9)*stand+nap*12;
  using(var g=Graphics.FromImage(frame)){
   if(land!=null)g.DrawImage(land,dirty,dirty,GraphicsUnit.Pixel);Transform(g);
   if(climbing<.1f&&Rig.Air<.08f){
   Shade(g,walk+4,-3,183+nap*35,31,182);Shade(g,walk-155,-6,111,20,110);
   foreach(var foot in legs)
    Shade(g,foot.X,foot.Y+foot.Lift-2,48,11,(int)(180*Math.Max(0,1-foot.Lift/38)));
   if(!companion)Shade(g,x,6,56,12,(int)Math.Max(20,178+y*.94f));
   }
  }
  var dst=frame.LockBits(viewport,ImageLockMode.ReadWrite,frame.PixelFormat);
  try{
   Pose(dst,tail,walk-251,-101+nap*15-walking*23+tuck,5-climbing*(47+rock*14)-Rig.Air*23+(float)Math.Sin(age*(2.1+happy*3))*4*stand+walking*16,202,67);
   DrawLeg(dst,0);DrawLeg(dst,1);
   Pose(dst,torso,bodyX-128,bodyY-205,tilt,128,205,sx,sy);
   DrawLeg(dst,2);
   if(climbing<=.5f&&Rig.Wash<.2f)DrawLeg(dst,3);
   Pose(dst,face,headX-167,headY-141,rotation,167,141,1-.12f*nap,1-.12f*nap);
   if(climbing>.5f||Rig.Wash>=.2f)DrawLeg(dst,3);
  }finally{frame.UnlockBits(dst);}
  using(var g=Graphics.FromImage(frame)){
   Transform(g);
   if(blink>.82f){
    var st=g.Save();g.TranslateTransform(headX,headY);g.RotateTransform(rotation);
    g.ScaleTransform(1-.12f*nap,1-.12f*nap);
    using(var pen=new Pen(Color.FromArgb((int)Math.Min(236,(blink-.82f)*1600),55,36,44),2.45f)){
     pen.StartCap=pen.EndCap=LineCap.Round;
     foreach(float eye in new[]{-44f,55f})g.DrawBezier(pen,eye-21,8,eye-10,16,eye+11,16,eye+21,8);
    }
    g.Restore(st);
   }
  if(companion){
   if(climbing>.92f){
    int index=wallSide==1?3:2;var toe=legs[index];float swingPaw;
    Rig.Contact(index,out swingPaw);
    if(swingPaw<.2f)using(var claw=new Pen(Color.FromArgb(162,254,233,207),3.5f))
     for(int n=-1;n<=1;n++)g.DrawLine(claw,toe.X+wallSide*8+n*9,toe.Y-6,toe.X+wallSide*13+n*9,toe.Y+4);
   }
   return;
  }
  using(var thread=new Pen(Color.FromArgb(155,28,59),3.9f)){
   thread.StartCap=thread.EndCap=LineCap.Round;
   for(int i=0;i<2;i++){
    float f=23+(float)Math.Sin(spin*.018)*8;
    g.DrawBezier(thread,x,y+20,x-36,61,x-118,-7,x-155,f);
    g.DrawBezier(thread,x-155,f,x-207,47,x-227,17,x-180,13);
    g.DrawBezier(thread,x-180,13,x-137,8,x-155,49,x-259,35);
    thread.Color=Color.FromArgb(245,93,106);thread.Width=2.1f;
   }
  }
   g.TranslateTransform(x,y);g.RotateTransform(spin);g.DrawImage(yarn,-40,-40,80,80);
  }
 }
 public Rectangle Render(Bitmap frame,Bitmap land,Point target,float dt,bool force,bool eco){
  delay+=dt;
  if(!force&&target==previous&&!manualRelease&&!manualHold&&sinceThrow>0&&((eco&&Sleeping&&nap>.993f&&idle>SleepAfter)||delay<(Sleeping&&idle>SleepAfter?.38f:eco?.07f:.042f)))return Rectangle.Empty;
  if(!force&&delay<(eco?.062f:.031f))return Rectangle.Empty;
  float elapsed=Math.Min(.4f,delay);delay=0;Gesture(target,elapsed);
  while(elapsed>0){float part=Math.Min(.017f,elapsed);Simulate(target,part);elapsed-=part;}
  var here=Rectangle.Intersect(viewport,Rectangle.FromLTRB((int)(cx+u*Math.Min(walk-291,x-270)),(int)(ground+Math.Min(-533,y-62)*u),
      (int)(cx+u*Math.Max(walk+292,x+62)+2),(int)(ground+65*u+2)));
  Rectangle dirty=force?viewport:Rectangle.Union(last,here);last=here;
  Paint(frame,land,dirty);
  return dirty;
 }
 public void Dispose(){foreach(var b in new[]{face,tail,torso,left,right,yarn})b.Dispose();}
}
