using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

// All positions are in surface-local physical pixels. No handles are used for
// drawing. An opaque key lets an existing drift follow a moving window.
struct Lip {
 public long Key;
 public int Left,Right,Y;
 public bool Floor;
 public Lip(long key,int left,int right,int y,bool floor=false){
  Key=key;Left=left;Right=right;Y=y;Floor=floor;
 }
}

// Only explicit Eco / automatic battery Eco may sleep. Reduced detail
// still needs to advance the particles and the taskbar plow.
enum SnowLimit { Normal, Sleep, Focus, Guard }
sealed class Snow {
 public static void PaintVillage(Bitmap target,string asset="snow"){
  using(var stream=typeof(Snow).Assembly.GetManifestResourceStream(asset))
  using(var bg=Image.FromStream(stream))
  using(var g=Graphics.FromImage(target)){
   float s=Math.Max(target.Width/(float)bg.Width,target.Height/(float)bg.Height);
   int w=(int)Math.Ceiling(s*bg.Width),h=(int)Math.Ceiling(s*bg.Height);
   g.InterpolationMode=InterpolationMode.HighQualityBicubic;
  using(var wrap=new ImageAttributes()){
    wrap.SetWrapMode(WrapMode.TileFlipXY);
    g.DrawImage(bg,new Rectangle((int)((target.Width-w)*.61f),(target.Height-h)/2,w,h),0,0,bg.Width,bg.Height,GraphicsUnit.Pixel,wrap);
   }
  }
 }
 sealed class Drift {
  public Lip E;
  public float[] Depth,Max;
  public float Dx;
  public float Load;
  public Point Anchor;
  public bool Seen;
  public int Bin(float x){return Math.Max(0,Math.Min(Depth.Length-1,(int)Math.Round((x-E.Left)/Dx)));}
  public float Surface(float x){
   float f=Math.Max(0,Math.Min(Depth.Length-1,(x-E.Left)/Dx));
   int i=Math.Min(Depth.Length-2,(int)f);
   return E.Y-(Depth[i]+(Depth[i+1]-Depth[i])*(f-i));
  }
  public void Deposit(float x,float amount,float u){
   int bin=Bin(x);
   for(int i=Math.Max(0,bin-2);i<=Math.Min(Depth.Length-1,bin+2);i++){
    float weight=i==bin?.42f:Math.Abs(i-bin)==1?.23f:.06f;
    Depth[i]=Math.Min(16*u,Depth[i]+amount*weight);
   }
  }
  public Drift(Lip e,float u){
   E=e;Anchor=new Point(e.Left,e.Y);
   int n=Math.Min(1024,Math.Max(2,(int)((e.Right-e.Left)/(5*u))));
   Dx=(e.Right-e.Left)/(float)n;
   Depth=new float[n+1];Max=new float[n+1];
   for(int i=0;i<=n;i++){
    float f=i*.19f+(e.Key%31);
    float h=(float)(8+3.1*Math.Sin(f)+1.85*Math.Cos(f*1.7)+1.1*Math.Sin(f*3.1));
    float ramp=e.Floor?1:Math.Min(1,Math.Min(i,n-i)*.54f);
    Max[i]=h*u*ramp;Depth[i]=Max[i]*.72f;
   }
  }
 }
 struct Grain {public float X,Y,Vx,Vy,Life,R;public long Owner;}
 struct Flake {public float X,Y,Depth,Phase,Vx,Vy;}
 readonly List<Drift> banks=new List<Drift>(5);
 readonly Grain[] dust=new Grain[96];
 readonly Flake[] flakes=new Flake[116];
 readonly Random rand=new Random(29071);
 readonly Rectangle screen;
 readonly float u;
 float age,still,rest,cool,progress,fallSpeed,nextPass=12,plow=2,bounce;
 float bx,by,heldX,heldY;
 bool falling,press,dragging,hasMoved,mayLift=true;
 int grains,parts;
 Point prev=new Point(-10000,-10000),origin;
 Drift support,source;
 public bool Interactive=true,Pressed=false,Released=false;
 public float FlakeSize=1,FlakeSpeed=1;
 public float Wind=-.14f;
 float gust;
 internal float Gust{get{return gust;}}
 public void Shake(long key){
  foreach(var d in banks)if(!d.E.Floor&&d.E.Key==key){
   int stride=Math.Max(1,d.Depth.Length/58);
   for(int i=0;i<d.Depth.Length;i++){
    if(i%stride==0&&d.Depth[i]>1.2f*u)Spray(d.E.Left+i*d.Dx,d.E.Y-d.Depth[i],1,82*gust,d.E.Key);
    d.Depth[i]*=.1f;
   }
  }
 }
 public int Parts{get{return parts;}}
 public bool Falling{get{return falling;}}
 public bool Holding{get{return source!=null;}}
 public bool Plowing{get{return plow<=1;}}
 public float Depth(long key,int x){foreach(var d in banks)if(d.E.Key==key)return d.Depth[d.Bin(x)];return 0;}
 public Point Stack{get{return new Point((int)bx,(int)by);}}
 public int DustCount{get{return grains;}}
 public bool Resting(Point pointer){
  if(activeFlakes>0||prev!=pointer||rest<5||Plowing||Holding||falling||grains>0||Pressed||Released||cool>0)return false;
  Changed=0;return true;
 }
 public Snow(Size size,float scale){
  screen=new Rectangle(Point.Empty,size);u=Math.Max(.6f,scale);
  for(int i=0;i<flakes.Length;i++)flakes[i]=new Flake{X=Rnd()*size.Width,Y=Rnd()*size.Height,Depth=Rnd(),Phase=Rnd()*6.28f};
 }
 float Rnd(){return (float)rand.NextDouble();}
 public void Sweep(){foreach(var d in banks)d.Load=0;plow=0;}
 public void ResetFigure(){parts=0;source=support=null;falling=false;progress=0;cool=.35f;}
 public void Sync(IList<Lip> edges){
  foreach(var d in banks)d.Seen=false;
  int accepted=0;
  foreach(var e in edges){
   if(e.Right-e.Left<25*u||e.Y<6||e.Y>screen.Height||accepted>=5)continue;
   Drift d=null;
   for(int i=0;i<banks.Count;i++)if(banks[i].E.Key==e.Key){d=banks[i];break;}
   if(d==null){d=new Drift(e,u);banks.Add(d);rest=0;}
   else{
    if(d.E.Left!=e.Left||d.E.Right!=e.Right||d.E.Y!=e.Y)rest=0;
    if(d==support)bx=Math.Min(e.Right-11*u,Math.Max(e.Left+11*u,bx+e.Left-d.E.Left));
    if(e.Right-e.Left!=d.E.Right-d.E.Left){
     var resized=new Drift(e,u);
     for(int i=0;i<resized.Depth.Length;i++){
      float x=i*resized.Dx;
      if(x<d.E.Right-d.E.Left)resized.Depth[i]=d.Depth[d.Bin(d.E.Left+x)];
     }
     d.Depth=resized.Depth;d.Max=resized.Max;d.Dx=resized.Dx;
    }
    // Detect a gradual drag too, even when each poll only moved a few pixels.
    bool shake=!e.Floor&&Math.Abs(d.Anchor.X-e.Left)+Math.Abs(d.Anchor.Y-e.Y)>10*u;
    d.E=e;
    if(shake){d.Anchor=new Point(e.Left,e.Y);Shake(e.Key);}
    if(d==support)by=d.Surface(bx)+2*u;
   }
   d.Seen=true;accepted++;
  }
  for(int i=banks.Count-1;i>=0;i--){
   var d=banks[i];if(d.Seen)continue;rest=0;
   if(d==support)Drop();
   if(d==source){source=null;progress=0;}
   for(int j=0;j<d.Depth.Length;j+=Math.Max(1,d.Depth.Length/44))
    if(d.Depth[j]>u)Spray(d.E.Left+j*d.Dx,d.E.Y-d.Depth[j],2,0,0);
   banks.RemoveAt(i);
  }
 }
 void Drop(){support=null;falling=parts!=0;fallSpeed=0;}
 void Spray(float x,float y,int amount,float vx,long owner){
  for(int i=0;i<amount&&grains<dust.Length;i++){
   dust[grains++]=new Grain{X=x,Y=y,Vx=(vx+(Rnd()-.5f)*110)*u,Vy=-(35+Rnd()*112)*u,
     Life=.63f+Rnd()*.33f,R=(.8f+Rnd()*2.2f)*u,Owner=owner};
  }
 }
 void Cut(Drift d,float left,float right,float vx,bool truck){
  int from=d.Bin(left),to=d.Bin(right);
  for(int i=from;i<=to;i++){
   float h=d.Depth[i];d.Depth[i]=Math.Min(h,.5f*u);
   if(truck)d.Load=Math.Min(1,d.Load+(h-d.Depth[i])*d.Dx/(380*u*u));
   if(h>1.3f*u)Spray(d.E.Left+d.Dx*i,d.E.Y-h,truck?2:4,vx,truck||d.E.Floor?0:d.E.Key);
  }
 }
 void Place(Drift d,float x){
  if(parts==3)ResetFigure();
  if(parts==0){
   bx=Math.Max(d.E.Left+12*u,Math.Min(x,d.E.Right-12*u));support=d;by=d.Surface(bx)+2*u;
  }
  parts++;bounce=.24f;cool=.36f;progress=0;source=null;mayLift=false;
  Spray(bx,by-(parts-1)*18*u,10,0,0);
 }
 Drift Nearest(Point p){
  Drift nearest=null;float best=22*u;
  foreach(var d in banks)if(p.X>=d.E.Left&&p.X<d.E.Right&&p.Y<=d.E.Y+2){
   float dist=Math.Abs(p.Y-d.Surface(p.X));if(dist<best){best=dist;nearest=d;}
  }
  return nearest;
 }
 void Input(Point p,float dt){
  float dx=p.X-prev.X,dy=p.Y-prev.Y;
  float speed=(float)Math.Sqrt(dx*dx+dy*dy)/Math.Max(.012f,dt)/u;
  bool down=Pressed&&!press,up=Released||!Pressed&&press;press=Pressed;Released=false;
  if(!Interactive||!screen.Contains(p)||falling){
   progress=0;source=null;still=0;mayLift=true;return;
  }
  var hit=Nearest(p);
  if(speed>48||Math.Abs(p.X-origin.X)+Math.Abs(p.Y-origin.Y)>6*u){still=0;origin=p;mayLift=true;}else still+=dt;
  if(source!=null){
   float ease=1-(float)Math.Exp(-dt*28);
   heldX+=(p.X-heldX)*ease;heldY+=(p.Y-heldY)*ease;
   if(Math.Abs(p.X-originLift.X)+Math.Abs(p.Y-originLift.Y)>10*u)hasMoved=true;
   bool stack=parts>0&&parts<3&&Math.Abs(p.X-bx)<35*u&&Math.Abs(p.Y-(by-20*u*parts))<40*u;
   if(up||down||!dragging&&hasMoved&&still>.28f&&(stack||hit!=null)){
    if(stack)Place(support,bx);
    else if(parts==0||parts==3)Place(hit??source,p.X);
    else{source=null;cool=.3f;Spray(p.X,p.Y,14,0,0);}
   }else if(!dragging&&still>3){source=null;cool=.3f;}
   return;
  }
  if(screen.Contains(prev)&&speed>80&&Math.Abs(dx)>2*u&&Math.Abs(dx)<screen.Width*.6){
   foreach(var d in banks){
    if(d.E.Floor||p.X<d.E.Left&&prev.X<d.E.Left||p.X>d.E.Right&&prev.X>d.E.Right)continue;
    int a=Math.Min(prev.Y,p.Y),b=Math.Max(prev.Y,p.Y);
    if(b<d.E.Y-23*u||a>d.E.Y+2||Math.Abs(dy)>45*u)continue;
    Cut(d,Math.Min(p.X,prev.X)-8*u,Math.Max(p.X,prev.X)+8*u,Math.Sign(dx)*46,false);
   }
  }
  progress=0;
  if(hit==null||cool>0&&!down)return;
  if(!down&&(!mayLift||still<.15f))return;
  progress=down?1:Math.Min(1,(still-.15f)/.58f);
  if(progress<1)return;
  source=hit;originLift=p;hasMoved=false;dragging=down;
  heldX=p.X;heldY=p.Y;progress=0;
  Cut(hit,p.X-10*u,p.X+10*u,0,false);
 }
 Point originLift;
 void Step(Point p,float dt,bool eco,int strength,bool snowing,SnowLimit limit){
  age+=dt;cool-=dt;bounce=Math.Max(0,bounce-dt);
  gust+=(Wind*(1+.055f*(float)Math.Sin(age*.91)+.032f*(float)Math.Sin(age*2.2))-gust)*Math.Min(1,dt*3);
  rest=p==prev?rest+dt:0;
  bool sleep=eco&&limit==SnowLimit.Sleep;
  if(!Plowing&&!sleep&&snowing&&strength>0){
   nextPass=Math.Max(0,nextPass-dt);
   if(nextPass==0)foreach(var d in banks)if(d.E.Floor&&d.Depth[d.Depth.Length/2]>=2*u){Sweep();break;}
  }
  float before=plow;
  if(Plowing){plow+=dt/Math.Max(4,screen.Width/(165*u));if(plow>1)nextPass=42+Rnd()*22;}
  foreach(var d in banks){
   float grow=snowing?dt*u*strength*.0056f:0;
   for(int i=0;i<d.Depth.Length;i++){
    float bias=gust*(2f*i/(d.Depth.Length-1)-1);
    float cap=Math.Min(16*u,d.Max[i]*(1+.44f*bias));
    float h=d.Depth[i];
    float settle=grow*(.48f+.065f*d.Max[i]/u)*Math.Max(.14f,1+bias*.62f);
    d.Depth[i]=h>cap?Math.Max(cap,h-grow*.55f):Math.Min(cap,h+settle);
   }
   if(d.E.Floor&&before<=1){
    float left=TruckX(d,plow)-30*u,right=TruckX(d,before)-24*u;
    if(right>d.E.Left&&left<d.E.Right)Cut(d,left,right,-74,true);
   }
  }
  Input(p,dt);prev=p;
  if(support!=null)by=support.Surface(bx)+2*u;
  if(falling){
   float from=by;fallSpeed+=dt*Math.Max(760*u,screen.Height*3.6f);by+=dt*fallSpeed;
   foreach(var d in banks)if(bx>=d.E.Left&&bx<=d.E.Right&&from<d.E.Y&&by>=d.E.Y&&
    (support==null||d.E.Y<support.E.Y))support=d;
   if(support!=null){falling=false;by=support.Surface(bx)+2*u;bounce=.36f;Spray(bx,by,26,0,0);}
   else if(by>screen.Height+80*u)ResetFigure();
  }
  for(int i=grains-1;i>=0;i--){
   Grain a=dust[i];a.Life-=dt;
   float drag=1-(float)Math.Exp(-dt*(2.1+u/Math.Max(.4f,a.R)));
   a.Vx+=(gust*85*u-a.Vx)*drag;
   float oldY=a.Y;a.X+=a.Vx*dt;
   a.Vy+=(Math.Min(540*u,255*u+a.R*95)-a.Vy)*(1-(float)Math.Exp(-dt*2.65));
   a.Y+=dt*a.Vy;
   if(a.Owner!=0&&a.Vy>0)foreach(var d in banks){
    if(d.E.Key==a.Owner||a.X<d.E.Left||a.X>d.E.Right)continue;
    float lip=d.Surface(a.X);
    if(oldY<lip&&a.Y>=lip){
     d.Deposit(a.X,a.R*.33f,u);
     a.Life=0;break;
    }
   }
   if(a.Life<=0||a.Y>screen.Height)dust[i]=dust[--grains];else dust[i]=a;
  }
  activeFlakes=!snowing||strength<=0?0:eco?3+strength*36/100:5+strength*111/100;
  if(eco&&rest>4){
   int floor=sleep?0:limit==SnowLimit.Guard?2+strength/10:3+strength/5;
   if(sleep)activeFlakes=0;
   else activeFlakes-=(int)(Math.Max(0,activeFlakes-floor)*Math.Min(1,rest-4));
  }
  float slope=(float)Math.Tan(Math.Min(1,Math.Max(-1,gust))*Math.PI*65/180);
  float response=1-(float)Math.Exp(-dt*5);
  for(int i=0;i<activeFlakes;i++){
   Flake f=flakes[i];float z=f.Depth;
   float oldY=f.Y,speed=(21+70*z*z)*u*FlakeSpeed;
   float sway=(float)Math.Sin(age*(.65f+.8f*z)+f.Phase);
   float flutter=(float)Math.Sin(age*2.17f+f.Phase*3);
   float vx=slope*speed+(sway*(8+9*z)+flutter*3)*u;
   float vy=speed*(1+.09f*flutter);
   float x=f.X-p.X,y=f.Y-p.Y;
   float proximity=1-(x*x+y*y)/(6400*u*u);
   if(Interactive&&proximity>0){vx+=x*proximity*2.4f;vy+=y*proximity*1.35f;}
   f.Vx+=(vx-f.Vx)*response;f.Vy+=(vy-f.Vy)*response;
   f.X+=dt*f.Vx;f.Y+=dt*f.Vy;
   if(f.X<0)f.X+=screen.Width;if(f.X>screen.Width)f.X-=screen.Width;
   float r=Radius(f),landing=screen.Height+r;
   Drift hit=null;
   foreach(var bank in banks){
    if(f.X<bank.E.Left||f.X>bank.E.Right||oldY>bank.E.Y||f.Y+r<bank.E.Y-16*u)continue;
    float lip=bank.Surface(f.X);
    if(oldY<=lip&&f.Y+r>=lip&&lip<landing){hit=bank;landing=lip;}
   }
   if(hit!=null||f.Y>landing){
    if(hit!=null)hit.Deposit(f.X,r*.55f,u);
    f.Y=-r-Rnd()*14*u;f.X=Rnd()*screen.Width;f.Phase=Rnd()*6.28f;
   }
   flakes[i]=f;
  }
 }
 internal int activeFlakes;
 float TruckX(Drift d,float t){return d.E.Right+36*u-t*(d.E.Right-d.E.Left+76*u);}
 // Save only the narrow strips and sprites being touched. Restore the entire
 // set before the next scene tick, even if the snow setting was switched off.
 const int Capacity=248;
 readonly Rectangle[] patch=new Rectangle[Capacity];
 public readonly Rectangle[] Damage=new Rectangle[Capacity*2];
 public int Changed{get;private set;}
 int restored;
 // A flake's old and new positions tend to overlap. Publish one local
 // rectangle in that case. Leave large jumps and distant lights separate.
 public int Coalesce(Rectangle[] output){
  int n=0;
  for(int i=0;i<Math.Max(restored,count);i++){
   if(i>=restored){output[n++]=patch[i];continue;}
   var old=Damage[i];
   if(i<count){
    var next=patch[i];var box=Rectangle.Union(old,next);
    if(box.Width*box.Height<=old.Width*old.Height+next.Width*next.Height+128){output[n++]=box;continue;}
    output[n++]=next;
   }
   output[n++]=old;
  }
  return n;
 }
 int[] pixels;
 int used,count;
 public int CacheBytes{get{return pixels==null?0:pixels.Length*4;}}
 bool Keep(float l,float t,float r,float b){
  var box=Rectangle.Intersect(screen,Rectangle.FromLTRB((int)Math.Floor(l),(int)Math.Floor(t),(int)Math.Ceiling(r),(int)Math.Ceiling(b)));
  if(box.Width<1||box.Height<1||count==Capacity||used+box.Width*box.Height>pixels.Length)return false;
  patch[count++]=Damage[Changed++]=box;used+=box.Width*box.Height;return true;
 }
 unsafe void Copy(Bitmap frame,bool restore){
  if(count==0)return;
  var bits=frame.LockBits(screen,ImageLockMode.ReadWrite,frame.PixelFormat);
  try{
   int k=0;
   for(int i=0;i<count;i++){
    var box=patch[i];
    for(int y=box.Top;y<box.Bottom;y++){
     int* p=(int*)((byte*)bits.Scan0+bits.Stride*y)+box.Left;
     if(restore){for(int x=0;x<box.Width;x++)p[x]=pixels[k++];}
     else{for(int x=0;x<box.Width;x++)pixels[k++]=p[x];}
    }
   }
  }finally{frame.UnlockBits(bits);}
 }
 public void Restore(Bitmap frame){
  Copy(frame,true);Array.Copy(patch,Damage,count);restored=Changed=count;used=count=0;
 }
 readonly bool[] emit=new bool[Capacity];
 readonly bool[] track=new bool[5],vehicle=new bool[5];
 // Localized tungsten windows in the embedded village, in source pixels.
 // Fade only the warm light and its spill. Shadows, snow and mullions remain.
 static readonly Rectangle[] homes={
  new Rectangle(500,797,69,116),new Rectangle(665,792,81,111),new Rectangle(1166,795,72,89),
  new Rectangle(1341,720,99,83),new Rectangle(1470,785,90,88),new Rectangle(1393,832,76,79),
  new Rectangle(916,587,65,68),new Rectangle(751,625,49,55),new Rectangle(1183,550,54,62),
  new Rectangle(1250,517,50,64),new Rectangle(883,575,34,70),new Rectangle(810,598,40,59)};
 readonly Rectangle[] lights=new Rectangle[homes.Length];
 readonly float[] dim=new float[homes.Length];
 public int Dimmed{get;private set;}
 void PrepareLights(bool eco){
  Dimmed=0;
  float scale=Math.Max(screen.Width/1672f,screen.Height/941f);
  int dx=(int)((screen.Width-Math.Ceiling(scale*1672))*.61),dy=(int)(screen.Height-Math.Ceiling(scale*941))/2;
  for(int i=0;i<homes.Length;i++){
   var r=homes[i];
   float period=21.6f+i*1.43f;
   float phase=(age+i*10.31f+period-2.6f)%period;
   float fade=Math.Min(1,Math.Min(phase/.67f,(5.4f+i%3-phase)/1.3f));
   dim[i]=0;
   if(fade<=0||eco&&rest>4)continue;
   if(!Keep(dx+scale*r.Left,dy+scale*r.Top,dx+scale*r.Right,dy+scale*r.Bottom))continue;
   lights[i]=patch[count-1];dim[i]=fade*fade*(3-2*fade);Dimmed++;
  }
 }
 unsafe void BackgroundDetails(Bitmap frame){
  if(Dimmed==0&&banks.Count==0)return;
  var bits=frame.LockBits(screen,ImageLockMode.ReadWrite,frame.PixelFormat);
  try{
   for(int i=0;i<banks.Count;i++)if(track[i])PaintBank(bits,banks[i]);
   for(int i=0;i<homes.Length;i++)if(dim[i]>0){
    Rectangle r=lights[i];
    for(int y=r.Top;y<r.Bottom;y++){
     uint* row=(uint*)((byte*)bits.Scan0+bits.Stride*y);
     for(int x=r.Left;x<r.Right;x++){
      uint v=row[x];
      int red=(int)((v>>16)&255),blue=(int)(v&255);
      if(red<=blue+7)continue;
      float edge=Math.Min(1f,Math.Min(Math.Min(x-r.Left,r.Right-x),Math.Min(y-r.Top,r.Bottom-y))*7f/Math.Max(1,r.Width));
      float t=dim[i]*edge*Math.Min(1,(red-blue-7)/48f);
      int green=(int)((v>>8)&255);
      int rr=(int)(red+(22-red)*t),gg=(int)(green+(31-green)*t),bb=(int)(blue+(48-blue)*t);
      row[x]=0xff000000u|(uint)(rr<<16|gg<<8|bb);
     }
    }
   }
  }finally{frame.UnlockBits(bits);}
 }
 public void Render(Bitmap frame,Point p,float dt,bool eco,int strength,bool snowing,SnowLimit limit=SnowLimit.Sleep){
  Step(p,Math.Min(.09f,dt),eco,strength,snowing,limit);
  if(pixels==null)pixels=new int[Math.Min(393216,Math.Max(98304,(screen.Width+900)*100))];
  bool body=parts>0&&Keep(bx-25*u,by-68*u,bx+25*u,by+5*u);
  bool held=Holding&&Keep(heldX-17*u,heldY-17*u,heldX+17*u,heldY+17*u);
  bool hint=progress>0&&Keep(p.X-18*u,p.Y-18*u,p.X+18*u,p.Y+18*u);
  for(int i=0;i<banks.Count;i++){
   Drift d=banks[i];var e=d.E;
   track[i]=Keep(e.Left-2,e.Y-18*u-2,e.Right+2,e.Y+2);
   float x=TruckX(d,plow);
   vehicle[i]=Plowing&&e.Floor&&Keep(x-61*u-2,e.Y-44*u,x+32*u,e.Y+4*u);
  }
  for(int i=0;i<grains;i++){
   var a=dust[i];float r=a.R+2;emit[i]=Keep(a.X-r,a.Y-r,a.X+r,a.Y+r);
  }
  for(int i=0;i<activeFlakes;i++){
   var f=flakes[i];float r=Radius(f)*2+2;emit[96+i]=Keep(f.X-r,f.Y-r,f.X+r,f.Y+r);
  }
  PrepareLights(eco);
  Copy(frame,false);BackgroundDetails(frame);
  using(var g=Graphics.FromImage(frame)){
   g.SmoothingMode=SmoothingMode.AntiAlias;
   using(var ink=new SolidBrush(Color.White)){
    for(int i=0;i<activeFlakes;i++)if(emit[96+i]){
     var f=flakes[i];float r=Radius(f);
     // A soft edge on the nearest flakes and a gently turning, uneven core.
     if(f.Depth>.68f){
      ink.Color=Color.FromArgb(48,224,242,255);
      g.FillEllipse(ink,f.X-r*1.28f,f.Y-r*1.28f,r*2.56f,r*2.56f);
      r*=.8f;
     }
     float tilt=(float)Math.Sin(f.Phase+age*(1.3f+f.Depth));
     float ry=r*(.86f+.14f*tilt);
     ink.Color=Color.FromArgb((int)(84+f.Depth*(95+21*tilt)),240,249,255);
     g.FillEllipse(ink,f.X-r,f.Y-ry,2*r,2*ry);
    }
    for(int i=0;i<grains;i++)if(emit[i]){
     var a=dust[i];ink.Color=Color.FromArgb((int)(250*Math.Min(1,a.Life*4)),225,242,255);
     g.FillEllipse(ink,a.X-a.R,a.Y-a.R,a.R*2,a.R*2);
    }
   }
   for(int i=0;i<banks.Count;i++){
    var d=banks[i];
    if(vehicle[i]){
     var save=g.Save();g.TranslateTransform(TruckX(d,plow),d.E.Y);g.ScaleTransform(u,u);
    float volume=(float)Math.Sqrt(d.Load);
     using(var mound=new GraphicsPath()){
     mound.AddBezier(-29,0,-29-26*volume,0,-29-20*volume,-15*volume,-25,-17*volume);
     mound.AddLine(-25,-17*volume,-29,0);if(volume>0)g.FillPath(Brushes.AliceBlue,mound);
     }
     Truck(g,age);g.Restore(save);
    }
   }
   if(body){
    var save=g.Save();g.TranslateTransform(bx,by);
    g.ScaleTransform(u,u*(1-bounce*.49f));if(falling)g.RotateTransform((float)Math.Sin(age*9)*7);
    Figure(g);g.Restore(save);
   }
   if(held){var save=g.Save();g.TranslateTransform(heldX,heldY);g.ScaleTransform(u,u);Ball(g,0,parts==1?10:parts==2?8:12);g.Restore(save);}
   if(hint)using(var pen=new Pen(Color.White,2*u))g.DrawArc(pen,p.X-14*u,p.Y-14*u,28*u,28*u,-90,360*progress);
  }
 }
 float Radius(Flake f){return (.74f+f.Depth*f.Depth*1.89f)*u*FlakeSize;}
 // The village is opaque. Shade only the covered pixels in each saved strip,
 // with fractional edge coverage instead of a new GDI+ clip on every tick.
 unsafe void PaintBank(BitmapData bits,Drift d){
  int bottom=Math.Min(bits.Height,d.E.Y);
  int right=Math.Min(bits.Width,d.E.Right);
  for(int x=Math.Max(0,d.E.Left);x<right;x++){
   float height=d.E.Y-d.Surface(x+.5f);
   int rows=Math.Min(bottom,(int)Math.Ceiling(height));
   if(rows<=0)continue;
   uint* col=(uint*)((byte*)bits.Scan0+bits.Stride*(bottom-1))+x;
   for(int j=0;j<rows;j++){
    float depth=(height-j-.5f)/u;
    int shade=(int)Math.Min(106,Math.Max(0,depth*13)+Math.Max(0,1.4f-j/u)*14);
    int r=249-shade,g=253-shade*2/3,b=255-shade/3;
    if(height-j<1){
     float a=height-j;uint old=*col;
     r=(int)(r*a+((old>>16)&255)*(1-a));
     g=(int)(g*a+((old>>8)&255)*(1-a));
     b=(int)(b*a+(old&255)*(1-a));
    }
    *col=0xff000000u|(uint)(r<<16|g<<8|b);
    col-=bits.Stride/4;
   }
  }
 }
 static void Ball(Graphics g,float y,float r){
  using(var path=new GraphicsPath()){
   path.AddEllipse(-r,y-r,2*r,2*r);
   using(var b=new PathGradientBrush(path)){
    b.CenterPoint=new PointF(-r*.36f,y-r*.46f);b.CenterColor=Color.White;b.SurroundColors=new[]{Color.FromArgb(154,192,226)};
    b.FocusScales=new PointF(.35f,.35f);g.FillPath(b,path);
   }
  }
 }
 void Figure(Graphics g){
  Ball(g,-11,12);if(parts==1)return;
  Ball(g,-29,10.2f);if(parts==2)return;
  using(var wood=new Pen(Color.FromArgb(93,56,46),1.65f)){
   wood.StartCap=wood.EndCap=LineCap.Round;
   for(int i=-1;i<=1;i+=2){g.DrawLine(wood,i*8,-29,i*19,-36);g.DrawLine(wood,i*16,-34,i*16,-38);}
  }
  Ball(g,-45,8.6f);
  using(var ink=new SolidBrush(Color.FromArgb(26,41,62))){
   for(int i=-1;i<=1;i+=2)g.FillEllipse(ink,i*3-1,-48,2.1f,2.4f);
   for(int i=0;i<3;i++)g.FillEllipse(ink,-1.3f,-32+i*6,2.6f,2.6f);
   using(var smile=new Pen(ink,1))g.DrawArc(smile,-3,-45,6,4,22,136);
   g.FillPolygon(Brushes.DarkOrange,new[]{new PointF(-1,-45),new PointF(6,-44),new PointF(0,-43)});
   float w=(float)Math.Sin(age*4)*2;
   using(var stitch=new Pen(Color.FromArgb(205,37,48),4.3f)){
    stitch.StartCap=stitch.EndCap=LineCap.Round;
    g.DrawBezier(stitch,4,-38,12,-37,10+w,-29,15+w,-28);
    g.DrawBezier(stitch,-7,-38,-4,-36,3,-36,7,-38);
   }
   g.RotateTransform(-8);
   using(var cap=Studio.Round(new RectangleF(-3,-61,14,11),2))g.FillPath(ink,cap);
   g.FillRectangle(Brushes.Firebrick,-3,-55,14,3);g.FillRectangle(ink,-6,-53,20,3);
  }
 }
 public static void Truck(Graphics g,float time){
  using(var ink=new SolidBrush(Color.FromArgb(30,46,68)))
  using(var yellow=new LinearGradientBrush(new Point(0,-25),new Point(0,-6),Color.FromArgb(255,235,75),Color.FromArgb(255,166,10))){
   using(var tracks=Studio.Round(new RectangleF(-16,-11,37,11),5))g.FillPath(ink,tracks);
   for(int i=0;i<4;i++){int x=i*9-11;g.FillEllipse(Brushes.SlateGray,x-3.5f,-9,7,7);g.FillEllipse(Brushes.LightSteelBlue,x-1.6f,-7,3.2f,3.2f);}
   using(var body=Studio.Round(new RectangleF(-19,-18,42,10),2))g.FillPath(yellow,body);
   using(var cab=Studio.Round(new RectangleF(-9,-32,23,17),3))g.FillPath(yellow,cab);
   g.FillRectangle(ink,-7,-29,18,11);
   g.FillRectangle(Brushes.LightSkyBlue,-6,-28,9,9);g.FillRectangle(Brushes.SteelBlue,5,-28,5,9);
   g.FillRectangle(Brushes.OrangeRed,0,-36,5,4);
   if(Math.Sin(time*14)>0)g.FillEllipse(Brushes.Gold,-1,-38,7,7);
   g.FillRectangle(Brushes.LightYellow,-19,-16,5,4);g.FillRectangle(ink,-25,-10,8,4);
   g.FillPolygon(Brushes.OrangeRed,new[]{new Point(-30,0),new Point(-25,-15),new Point(-21,-15),new Point(-24,0)});
   g.FillRectangle(Brushes.LightSteelBlue,-31,-3,8,3);
  }
 }
 // Only loose grains crossing a window edge need a short-lived foreground
 // pass. Return a bounded, local area for one window at a time.
 public Rectangle Spill(out long owner){
  owner=0;Rectangle r=Rectangle.Empty;
  for(int i=grains-1;i>=0;i--){
   var a=dust[i];if(a.Owner==0||owner!=0&&a.Owner!=owner)continue;
   foreach(var d in banks)if(d.E.Key==a.Owner&&a.Y>=d.E.Y&&a.X>d.E.Left&&a.X<d.E.Right){
    if(owner==0){owner=a.Owner;r=new Rectangle((int)a.X-136,d.E.Y,272,216);r.Intersect(new Rectangle(d.E.Left,d.E.Y,d.E.Right-d.E.Left,216));}
    return r;
   }
  }
  return r;
 }
 public void Powder(Graphics g,long owner){
  for(int i=0;i<grains;i++){
   Grain a=dust[i];if(a.Owner!=owner)continue;
   float r=Math.Max(.75f,a.R*Math.Min(1,a.Life*5));
   g.FillEllipse(Brushes.AliceBlue,a.X-r,a.Y-r,r*2,r*2);
  }
 }
}
