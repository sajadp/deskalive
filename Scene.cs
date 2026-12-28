using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;

sealed class Scene:IDisposable {
 readonly Coast coast;
 public Bitmap Water,Land,Frame;
 public float Scale;
 public bool Eco=false;
 internal SnowLimit IdleSnow=SnowLimit.Sleep;
 internal Snow Winter;
 Kitten kitten;
 Aurora aurora;
 public Bands Spectrum=default(Bands);
 public bool Listening=false,DirectSky=false;
 public Bitmap SkyFrame{get{return aurora==null?null:aurora.Surface;}}
 internal readonly Visitors Guests=new Visitors();
 public bool SnowEnabled{get{return theme.Id==22&&!SuppressEffects&&(preset==null||preset.Snow!=2);}}
 public Snow SnowLayer(){return Winter??(Winter=new Snow(Frame.Size,Scale));}
 public void Toss(){if(kitten!=null)kitten.Toss();}
 public void HoldYarn(bool down){if(kitten!=null)kitten.Hold(down);}
 public readonly Atmosphere Air=new Atmosphere(Guid.NewGuid().GetHashCode());
 public bool SuppressEffects=false;
 public float AudioLevel=0,AudioBeat=0;
 WorldPreset preset;
 SkyState sky;
 bool relight,gardenPending;
 // Copy opaque base pixels without GDI+ scaling or an intermediate full screen.
 [System.Runtime.InteropServices.DllImport("kernel32.dll",EntryPoint="RtlMoveMemory")]
 static extern unsafe void Move(byte* to,byte* from,UIntPtr bytes);
 internal static unsafe void RestoreBase(Bitmap frame,Bitmap source,Rectangle area){
  if(area.Width<1||area.Height<1)return;
  var a=source.LockBits(area,ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
  try{
   var b=frame.LockBits(area,ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
   try{
    uint bytes=(uint)area.Width*4;
    if(a.Stride==bytes&&b.Stride==bytes)Move((byte*)b.Scan0,(byte*)a.Scan0,(UIntPtr)(bytes*area.Height));
    else for(int j=0;j<area.Height;j++)Move((byte*)b.Scan0+j*b.Stride,(byte*)a.Scan0+j*a.Stride,(UIntPtr)bytes);
   }finally{frame.UnlockBits(b);}
  }finally{source.UnlockBits(a);}
 }
 public void Configure(WorldPreset value,SkyState light){
  if(!ReferenceEquals(preset,value))Air.Reset();
  preset=value;
  if(sky==null||!sky.Same(light)){
   // Clock slots advance even when illumination stays constant. Never reset
   // a walk, splash or blink just because a minute boundary passed.
   relight|=sky==null||sky.Weather!=light.Weather||sky.Season!=light.Season||sky.Original!=light.Original||
    Math.Abs(sky.Day-light.Day)>.025f||Math.Abs(sky.Warm-light.Warm)>.025f||
    theme.Id==21&&Math.Abs(sky.Sun-light.Sun)>.0125f;
   if(relight)sky=light;
  }
 }
 public int Links;
 public long Renders;
 class Patch {public Point p;public float size;public bool live;}
 class Link {public Patch a,b;public bool live,was;public float size;}
 List<Patch> islands=new List<Patch>();
 List<Link> bridges=new List<Link>();
 float x,y,angle,phase;
 bool changing,first=true;
 Rectangle last;
 internal readonly Polar polar=new Polar();
 public Gaze Portrait{get{return studio.gaze;}}
 readonly Studio studio=new Studio();
 readonly Habitat theme;
 internal int ThemeId { get{return theme.Id;} }
 public int Blur=7,Tint=38,Gap=13,Bend=68,Curve=27;
 public void Glass(string path,int blur,int tint,int gap,bool reload,int bend=68,int curve=27){
  if(theme.Id!=11&&theme.Id!=24)return;
  if(reload){if(String.IsNullOrEmpty(path))theme.Ocean(Water);else Backdrop.Cover(Water,path);}
  Blur=blur;Tint=tint;Gap=gap;Bend=bend;Curve=curve;DrawLand(1);first=true;
 }
 public float Margin;
 public Scene(Size sz,float scale,int id=0,float margin=64){
  theme=new Habitat(id);Margin=margin;
  coast=new Coast(sz,scale,theme);Scale=scale;x=sz.Width*.58f;y=sz.Height*.48f;angle=-.32f;
  try{
   Water=new Bitmap(sz.Width,sz.Height,PixelFormat.Format32bppPArgb);
   gardenPending=id==21;
   if(!gardenPending)theme.Ocean(Water);
   Land=Water.Clone(new Rectangle(Point.Empty,sz),Water.PixelFormat);
   Frame=Water.Clone(new Rectangle(Point.Empty,sz),Water.PixelFormat);
  }catch{Dispose();throw;}
 }
 public void Dispose(){ClearReveal();Guests.Dispose();if(aurora!=null)aurora.Dispose();if(kitten!=null)kitten.Dispose();studio.Release();if(Water!=null)Water.Dispose();if(Land!=null)Land.Dispose();if(Frame!=null)Frame.Dispose();}
 static void Smooth(Graphics g){g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;}
 static Color C(int rgb,int alpha=255){return Color.FromArgb(alpha,(rgb>>16)&255,(rgb>>8)&255,rgb&255);}
 static void Dot(Graphics g,int c,float x,float y,float a,float b,int alpha=255){
  using(var brush=new SolidBrush(C(c,alpha)))g.FillEllipse(brush,x-a,y-b,a*2,b*2);
 }
 static void Shine(Graphics g,int c,float x,float y,float a,float b,int alpha){
  using(var path=new GraphicsPath()){
   path.AddEllipse(x-a,y-b,a*2,b*2);
   using(var brush=new PathGradientBrush(path)){
    brush.CenterColor=C(c,alpha);brush.SurroundColors=new[]{C(c,0)};
    brush.FocusScales=new PointF(.04f,.04f);g.FillPath(brush,path);
   }
  }
 }
 // Capture only the affected shores, then bake the new terrain once. The next
 // frames reveal the new pixels outwards without re-tracing every other island.
 sealed class Reveal {
  internal Rectangle Area;
  internal Point Center;
  internal Bitmap Before;
  internal bool Added;
 }
 readonly List<Reveal> changes=new List<Reveal>();
 float transition;
 internal int TerrainPasses {get;private set;}
 internal bool Revealing {get{return changes.Count>0;}}
 void ClearReveal(){
  foreach(var r in changes)r.Before.Dispose();
  changes.Clear();transition=0;
 }
 void CaptureChanges(List<Point> points){
  ClearReveal();
  var delta=new HashSet<Point>(points);
  foreach(var patch in islands)if(patch.live)delta.Remove(patch.p);
  var added=new HashSet<Point>(delta);
  var all=new HashSet<Point>(points);
  foreach(var patch in islands)if(patch.live&&!all.Contains(patch.p))delta.Add(patch.p);
  int reach=(int)Math.Ceiling((Margin*1.5+48)*Scale);
  // Cap temporary memory at four MiB, even on a large desktop rearrangement.
  if(delta.Count>8||4L*reach*reach*delta.Count>1048576)return;
  foreach(Point p in delta){
   var area=Rectangle.Intersect(new Rectangle(Point.Empty,Land.Size),new Rectangle(p.X-reach,p.Y-reach,reach*2,reach*2));
   if(area.Width<1||area.Height<1)continue;
   changes.Add(new Reveal{Area=area,Center=p,Before=Land.Clone(area,Land.PixelFormat),Added=added.Contains(p)});
  }
 }
 unsafe void RevealFrame(float dt){
  transition=Math.Min(1,transition+dt/.24f);
  if(transition>=1){ClearReveal();return;}
  foreach(var r in changes){
   var a=r.Area;
   float range=(Margin*1.5f+48)*Scale;
   float inv=1/(range*range);
   var prev=r.Before.LockBits(new Rectangle(Point.Empty,a.Size),ImageLockMode.ReadOnly,Frame.PixelFormat);
   try{
    var output=Frame.LockBits(a,ImageLockMode.ReadWrite,Frame.PixelFormat);
    try{
     for(int j=0;j<a.Height;j++){
      int* src=(int*)((byte*)prev.Scan0+j*prev.Stride);
      int* dst=(int*)((byte*)output.Scan0+j*output.Stride);
      int y=a.Top+j-r.Center.Y;
      for(int i=0;i<a.Width;i++){
       if(dst[i]==src[i])continue;
       int x=a.Left+i-r.Center.X;
       float d=Math.Min(1,(x*x+y*y)*inv);
       float edge=r.Added?d:1-d;
       float f=Math.Min(1,Math.Max(0,transition*2.7f-edge*1.7f));
       dst[i]=unchecked((int)0xff000000)|Habitat.Mix(src[i],dst[i],Ease(f));
      }
     }
    }finally{Frame.UnlockBits(output);}
   }finally{r.Before.UnlockBits(prev);}
  }
 }
 public void Set(List<Point> pts,bool instant){
  bool shore=theme.Id==0||theme.Id==9||theme.Id==16;
  if(instant)ClearReveal();
  else if(shore&&!first&&!changing)CaptureChanges(pts);
  HashSet<Point> wanted=new HashSet<Point>(pts);
  foreach(Patch a in islands){
   bool keep=wanted.Remove(a.p);
   if(a.live!=keep)changing=true;
   a.live=keep;
  }
  if(wanted.Count>0)changing=true;
  if(!changing&&!first)return;
  // Preserve the graph when a free-positioned icon shifts across a threshold.
  foreach(Patch a in islands)if(!a.live){
   Point nearest=Point.Empty; double best=24*Scale;
   foreach(Point p in wanted){
    double distance=Math.Sqrt(Math.Pow(p.X-a.p.X,2)+Math.Pow(p.Y-a.p.Y,2));
    if(distance<best){best=distance;nearest=p;}
   }
   if(best<24*Scale){a.p=nearest;a.live=true;wanted.Remove(nearest);}
  }
  foreach(Point p in wanted)islands.Add(new Patch{p=p,live=true});
  Links=0;
  foreach(Link b in bridges){b.was=b.live;b.live=false;}
  for(int i=0;i<islands.Count;i++)for(int j=0;j<i;j++){
   Patch a=islands[i],b=islands[j];if(!a.live||!b.live)continue;
   double d=Math.Sqrt(Math.Pow(a.p.X-b.p.X,2)+Math.Pow(a.p.Y-b.p.Y,2))/Scale;
   if(d>112)continue;
   Link found=null;
   foreach(Link l in bridges)if(l.a==a&&l.b==b){found=l;break;}
   if(d>96&&(found==null||!found.was))continue;
   if(found==null){found=new Link{a=a,b=b};bridges.Add(found);}
   found.live=true; Links++;
  }
  if(instant){DrawLand(1);first=true;}
 }
 static float Grow(float a,bool up,float dt){return Math.Max(0,Math.Min(1,a+(up?dt:-dt)/.42f));}
 static float Ease(float a){return a*a*(3-2*a);}
 void DrawLand(float dt){
  TerrainPasses++;
  DrawTerrain(dt);
  if(sky!=null&&theme.Id<23)sky.Light(Land,theme.Id);
 }
 void DrawTerrain(float dt){
  changing=false;
  foreach(Patch a in islands){a.size=Grow(a.size,a.live,dt);changing|=a.size>0&&a.size<1;}
  foreach(Link l in bridges){l.size=Grow(l.size,l.live,dt);changing|=l.size>0&&l.size<1;}
  bridges.RemoveAll(l=>l.size==0&&!l.live);
  islands.RemoveAll(a=>a.size==0&&!a.live);
  using(var g=Graphics.FromImage(Land)){
   Smooth(g);g.DrawImageUnscaled(Water,0,0);
   if(theme.Id>=10&&theme.Id!=16){if(theme.Id==11)studio.Lens.Paint(g,Water,islands.ConvertAll(a=>a.p),Scale,Gap,Blur,Tint,Bend,Curve);return;}
   coast.Reset();
   foreach(Patch a in islands){
     float r=Margin*Scale*Ease(a.size);
     coast.Stamp(a.p.X,a.p.Y,r);
     if(theme.Id==9){
      // Offset sand spits turn even single-icon islands into asymmetric cays.
      int seed=unchecked(a.p.X*38197+a.p.Y*397)&255;
      float theta=(seed-128)*.007f;
      float dx=(float)Math.Cos(theta)*r,dy=(float)Math.Sin(theta)*r;
      coast.Stamp(a.p.X+.89f*dx,a.p.Y+.89f*dy,.58f*r);
      coast.Stamp(a.p.X-.66f*dx+.34f*dy,a.p.Y-.66f*dy-.34f*dx,.62f*r);
     }
    }
   foreach(Link l in bridges)coast.Join(l.a.p,l.b.p,(Margin-4)*Scale*Ease(l.size));
   var icons=islands.ConvertAll(a=>a.p);
   coast.Paint(g,changing,icons);
   if(theme.Id==9)Guests.Layout(coast,Land.Size,Scale,changing);
    if(theme.Id==16)polar.Layout(coast,icons,Scale,Land.Size);
  }
 }
 public void ResizeShore(float value){
  ClearReveal();Margin=value;DrawLand(1);first=true;
 }
 public void Change(int id){
  ClearReveal();Guests.Dispose();
  if(aurora!=null){aurora.Dispose();aurora=null;}
  if(kitten!=null){kitten.Dispose();kitten=null;}Winter=null;
  studio.Release();Air.Reset();theme.Id=id;gardenPending=id==21;
  if(!gardenPending)theme.Ocean(Water);
  relight=sky!=null;
  if(!gardenPending)DrawLand(1);
  first=true;
 }
 static void Fin(Graphics g,int color,params PointF[] pts){using(var b=new SolidBrush(C(color,212)))g.FillClosedCurve(b,pts);}
 public static void Fish(Graphics g,float t,bool eco){Fish(g,t,eco,1,0,false);}
 // A travelling flex starts behind the head and grows towards the caudal fin.
 static void Fish(Graphics g,float t,bool eco,float effort,float turn,bool moon){
  Smooth(g);
  float q=(float)Math.Sin(t)*effort*6+turn*6;
  float mid=(float)Math.Sin(t+1)*effort*2.7f+turn*3;
  float tail=q*1.35f+(float)Math.Sin(t-.8)*effort*3;
  if(!eco)Shine(g,0x53ebce,0,0,32,19,53);
  Dot(g,0x001d30,3,7,17,7,72);
  for(int side=-1;side<=1;side+=2){
   Fin(g,moon?0x62aafa:0xf49b53,new PointF(-13,mid),new PointF(-22,q+4*side),new PointF(-31,tail+side*7),new PointF(-25,tail),new PointF(-20,q));
   float flap=side*(11+effort*(float)Math.Sin(t+.5));
   Fin(g,moon?0x78cdff:0xffd9a1,new PointF(6,side*4),new PointF(-5,flap),new PointF(-7,flap*.7f),new PointF(0,side*4));
  }
  var body=new[]{new PointF(15,0),new PointF(10,-5.7f),new PointF(1,-6.5f),new PointF(-9,mid-4),new PointF(-19,q-1.6f),new PointF(-19,q+1.6f),new PointF(-9,mid+4),new PointF(1,6.5f),new PointF(10,5.7f)};
  using(var b=new LinearGradientBrush(new RectangleF(-20,-8,36,16),C(moon?0xbfffff:0xffefd0),C(moon?0x327ee6:0xeb843c),90f))g.FillClosedCurve(b,body);
  Dot(g,moon?0x2172ae:0xe4491e,6,-.3f,6,5.6f);Dot(g,moon?0x6fdfff:0xff782a,-5,mid*.6f+1,4,3);
  Dot(g,moon?0x304ec7:0xda451c,-12,mid-1,2.4f,1.9f);
  Dot(g,0xfffaca,6,-2,3.8f,1,150);
  foreach(int i in new[]{-1,1})Dot(g,0x172935,10,i*3.6f,1.3f,1.3f);
  using(var pen=new Pen(C(0xffda87,215),1.2f))g.DrawBezier(pen,12,0,15,-3,19,-3,22,0);
  Shine(g,moon?0x62edff:0xffbd41,22,0,eco?9:18,eco?9:18,210);
  Dot(g,0xfff6b2,22,0,2.7f,2.7f);
 }
 float speed,bank,waterTime,activeTime,waveClock,previousWave,waveOpacity,wakeAge;
 Point oldTarget=new Point(-1,-1);
 PointF[] wake=new PointF[9];
 int wakeCount;
 public bool SurfChanged;
 public Rectangle[] ShoreBoxes{get{return theme.Id==16?polar.Areas:coast.Boxes;}}
 double Clearance(double a,double range){
  for(double dist=8;dist<range;dist+=7)
   if(coast.Dry(x+(float)Math.Cos(a)*Scale*(float)dist,y+(float)Math.Sin(a)*Scale*(float)dist))return dist;
  return range;
 }
 public Rectangle Tick(Point target,float dt){
  if(SnowEnabled&&Eco&&IdleSnow==SnowLimit.Sleep&&!relight&&!first&&Winter!=null&&Air.DamageCount==0&&Winter.Resting(target))return Rectangle.Empty;
  Guests.Restore(Frame);
  if(Winter!=null&&!SnowEnabled)first=true;
  if(Winter!=null)Winter.Restore(Frame);
  Air.Restore(Frame);
  if(changing&&(theme.Id==0||theme.Id==9||theme.Id==16)&&!relight){
   DrawLand(1);first=true;
  }
  if(relight||gardenPending){
   ClearReveal();theme.Sky=sky;
   if(theme.Id==21){
    Garden.Sky(Water,sky);gardenPending=false;
    studio.garden.SetSeason(sky==null?2:sky.Season);
    studio.garden.Daytime=sky!=null&&!sky.Original&&sky.Day>.45f;
   }
   DrawLand(1);first=true;relight=false;
  }
  bool step=Air.Step(dt,first,Eco,SuppressEffects,AudioLevel);
  float energy=(preset==null||SuppressEffects?0:Math.Min(1,AudioLevel+AudioBeat*.52f)*preset.Strength*.01f);
  studio.garden.Energy=polar.Energy=energy;
  float pace=preset==null?1:preset.Motion*.01f;
  if(preset!=null&&theme.Id==21){
   studio.garden.SwarmLimit=preset.Swarm;studio.garden.Breeze=SuppressEffects||Eco?0:preset.WindFlow*.01f;
   studio.garden.Shade=Eco||SuppressEffects?0:preset.Clouds;studio.garden.SunPosition=sky==null?.5f:sky.Sun;
  }
  if(Revealing)first=true;
  var rect=PaintBase(target,theme.Id==25?dt:dt*pace);
  if(Revealing)RevealFrame(Math.Min(.08f,dt));
  if((step||Air.DamageCount!=0)&&theme.Id<23)
   Air.Render(Frame,target,preset,sky,theme.Id,Eco,SuppressEffects,step,AudioLevel,AudioBeat);
  if(SnowEnabled){
   SnowLayer().FlakeSpeed=preset==null?1:preset.FlakeSpeed*.01f;
   SnowLayer().FlakeSize=preset==null?1:preset.FlakeSize*.01f;
   SnowLayer().Wind=preset==null?-.14f:preset.Wind*.01f;
   SnowLayer().Render(Frame,target,dt,Eco,preset==null?60:preset.SnowDensity,true,IdleSnow);
  }else if(Winter!=null){Winter=null;rect=new Rectangle(Point.Empty,Frame.Size);}
  if(!SuppressEffects&&(theme.Id==9||theme.Id==0))
   Guests.Draw(Frame,coast,theme.Id,preset,target,dt*pace,Eco);
  if(rect.IsEmpty&&(Air.DamageCount!=0||Winter!=null&&Winter.Changed>0))Renders++;
  return rect;
 }
 Rectangle PaintBase(Point target,float dt){
  SurfChanged=false;
  dt=Math.Min(.09f,dt);
  bool redraw=changing||first;
  if(theme.Id==25){
   if(aurora==null)aurora=new Aurora(Frame.Size,DirectSky);
   bool react=Listening&&!SuppressEffects;
   redraw|=aurora.Listening!=react;
   aurora.Listening=react;aurora.Signal=Spectrum;
   first=changing=false;
   aurora.Speed=preset==null?1:preset.Motion*.01f;
   aurora.Palette=preset==null?0:preset.Palette;
   aurora.Intensity=preset==null?1:.52f+preset.Strength*.008f;
   if(!aurora.Draw(Frame,target,dt,redraw,Eco||SuppressEffects,SuppressEffects?0:Math.Min(1,AudioLevel*.8f+AudioBeat*.43f)))return Rectangle.Empty;
   Renders++;return new Rectangle(Point.Empty,Frame.Size);
  }
  if(theme.Id==22||theme.Id==24){
   first=changing=false;
   if(!redraw)return Rectangle.Empty;
   using(var g=Graphics.FromImage(Frame))g.DrawImageUnscaled(Land,0,0);
   Renders++;return new Rectangle(Point.Empty,Frame.Size);
  }
  if(theme.Id==23){
   if(kitten==null)kitten=new Kitten(Frame.Size,preset==null?1:preset.CatSize*.01f);
   kitten.SleepAfter=preset==null?8.5f:preset.Sleep;
   first=changing=false;
   Rectangle area=kitten.Render(Frame,Land,target,dt,redraw,Eco);
   if(!area.IsEmpty)Renders++;return area;
  }
  if(theme.Id==16){
   if(changing)DrawLand(dt);
   var area=polar.Render(Frame,Land,coast,target,dt,Scale,redraw,Eco);
   first=false;if(!area.IsEmpty){SurfChanged=true;Renders++;}return area;
  }
  if(theme.Id>=10){
   if(changing)DrawLand(1);
   studio.gaze.Look=preset;
   Rectangle region=studio.Update(Frame,Land,theme.Id,target,dt,redraw,Eco);
   first=false;if(!region.IsEmpty)Renders++;return region;
  }
  if(target!=oldTarget||redraw||theme.Id==9){activeTime=2.6f;oldTarget=target;}
  if(!redraw&&activeTime<=0&&speed==0&&wakeCount==0)return Rectangle.Empty;
  if(changing)DrawLand(dt);
  activeTime=Math.Max(0,activeTime-dt);
  float dx=(target.X-x)/Scale,dy=(target.Y-y)/Scale;
  double d=Math.Sqrt(dx*dx+dy*dy);
  // Probe the coast ahead. Ease to a stop off the beach when the cursor is
  // on land. Otherwise lean into an open tangent to swim around a headland.
  double heading=Math.Atan2(dy,dx);
  if(!changing&&d>36){
   double clear=Clearance(heading,Math.Min(125,d));
   if(clear<Math.Min(125,d)){
    if(!coast.Dry(target.X,target.Y)&&activeTime>0){
     double best=clear,detour=0;
     for(int i=1;i<=5;i++)for(int k=-1;k<=1;k+=2){
      double side=.34*i*k,room=Clearance(heading+side,125);
      double score=room-11*i+Math.Cos(heading+side-angle)*18;
      if(score>best){best=score;detour=side;}
     }
     heading+=detour;clear=Clearance(heading,125);
    }
    d=Math.Min(d,clear);
   }
  }
  double delta=heading-angle;
  delta=Math.Atan2(Math.Sin(delta),Math.Cos(delta));
  float steer=d>38?(float)Math.Max(-4.3,Math.Min(4.3,delta*5.2)):0;
  bank+=(steer*.22f-bank)*Math.Min(1,dt*6);
  angle+=steer*dt;
  float desired=(float)(Math.Min(370,Math.Max(0,(d-34)*2.65))*Math.Max(.07,Math.Cos(delta)));
  speed+=(desired-speed)*(float)(1-Math.Exp(-dt*(desired<speed?9:4)));
  if(speed<2&&desired<2)speed=0;
  if(activeTime==0&&d<=37)speed=0;
  if(!coast.Dry(x,y)&&Clearance(angle,dt*speed+27)<dt*speed+27)speed=0;
  float step=dt*speed*Scale;
  x=Math.Max(0,Math.Min(Frame.Width,x+step*(float)Math.Cos(angle)));
  y=Math.Max(0,Math.Min(Frame.Height,y+step*(float)Math.Sin(angle)));
  float effort=Math.Min(1,speed/240);
  phase+=dt*(4+effort*10)*Math.Min(1,activeTime+effort);
  wakeAge+=dt;
  if(wakeAge>.045){
   wakeAge=0;
   if(speed>64&&!Eco){
    for(int i=wake.Length-1;i>0;i--)wake[i]=wake[i-1];
    wake[0]=new PointF(x-22*Scale*(float)Math.Cos(angle),y-22*Scale*(float)Math.Sin(angle));
    wakeCount=Math.Min(wake.Length,wakeCount+1);
   }else wakeCount=Math.Max(0,wakeCount-1);
  }
  int pad=(int)Math.Ceiling((theme.Id==9?64:54)*Scale);
  Rectangle here=new Rectangle((int)x-pad,(int)y-pad,2*pad,2*pad);
  for(int i=0;i<wakeCount;i++)here=Rectangle.Union(here,new Rectangle((int)wake[i].X-10,(int)wake[i].Y-10,20,20));
  Rectangle dirty=redraw?new Rectangle(Point.Empty,Frame.Size):Rectangle.Union(last,here);
  Rectangle screen=new Rectangle(Point.Empty,Frame.Size);
  dirty.Intersect(screen);
  waterTime+=dt;waveClock+=dt;
  SurfChanged=!changing&&(redraw||waveClock>=(Eco?.20f:.105f)||activeTime==0&&waveOpacity>0);
  using(var g=Graphics.FromImage(Frame)){
   if(SurfChanged){
    waveClock=0;previousWave=waterTime;waveOpacity=Math.Min(1,activeTime)*(Eco?.6f:1);
    if(!redraw)foreach(var box in coast.Boxes){
     var rect=Rectangle.Intersect(box,screen);
     if(rect.Width>0&&rect.Height>0)g.DrawImage(Land,rect,rect,GraphicsUnit.Pixel);
    }
   }else g.SetClip(dirty);
   g.DrawImage(Land,dirty,dirty,GraphicsUnit.Pixel);
   Smooth(g);
   if(waveOpacity>0&&!changing)coast.Waves(g,previousWave,waveOpacity);
   for(int i=wakeCount-1;i>0;i--){
    PointF a=wake[i],b=wake[i-1];if(coast.Dry(a.X,a.Y))continue;
    using(var pen=new Pen(C(theme[8],(wakeCount-i)*10),Scale*(1+i*.36f)))g.DrawLine(pen,a,b);
   }
   if(!coast.Dry(x,y)){
    g.TranslateTransform(x,y);g.ScaleTransform(Scale,Scale);g.RotateTransform(angle*57.29578f);
    if(theme.Id==9)Gulf.Dolphin(g,phase,effort,bank);
    else Fish(g,phase,Eco,.12f+effort*.88f,bank,theme.Id==1||theme.Id==4||theme.Id==8);
   }
  }
  last=here;first=false;Renders++;return dirty;
 }
}
