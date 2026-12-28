using System;
using System.Drawing;
using System.Drawing.Drawing2D;

// All fields in a shared preset are bounded numbers. No file paths, code,
// microphone setting, network access, city or sign-in choices are shareable.
sealed class WorldPreset {
 public int Schema=1,Theme=21,Clock=0,Season=0,Weather=0,Strength=60,Palette=0,Frequency=2;
 public int Radius=64,Blur=7,Tint=38,Gap=13,Bend=68,Curve=27,Snow=0;
 public int Motion=100,WindFlow=45,Clouds=60,Boats=2,Birds=4,CatSize=100,Sleep=9;
 public int RugDesign=0,RugScale=78,Fold=100,FlakeSize=100,FlakeSpeed=100,Swarm=5;
 public int RugLeft=5000,RugTop=5000,BeaconLeft=5000,BeaconTop=5000;
 public int AnchorX=5000,AnchorY=5000;
 public int Wind=-14,SnowDensity=60;
 // Birds, meteors, butterflies, drifting leaves, glints. 0 off, 1 ambient,
 // 2 follows pointer, 3 triggered by sound.
 public int[] Behavior={1,1,1,1,1};
 public bool Valid(){
  if(Motion<40||Motion>160||WindFlow<0||WindFlow>100||Clouds<0||Clouds>100||
   Boats<0||Boats>5||Birds<0||Birds>9||CatSize<55||CatSize>115||Sleep<3||Sleep>40||
   RugDesign<0||RugDesign>2||RugScale<25||RugScale>95||Fold<40||Fold>160||Swarm<1||Swarm>5||
   FlakeSize<50||FlakeSize>140||FlakeSpeed<50||FlakeSpeed>150)return false;
  foreach(int v in new[]{RugLeft,RugTop,BeaconLeft,BeaconTop,AnchorX,AnchorY})if(v<0||v>10000)return false;
  if(Wind< -100||Wind>100||SnowDensity<5||SnowDensity>100)return false;
  if(Schema!=1||(Worlds.Tile(Theme)<0)||Behavior==null||Behavior.Length!=5||
     Clock<0||Clock>5||Season<0||Season>4||Weather<0||Weather>5||Strength<0||Strength>100||
     Palette<0||Palette>3||Frequency<0||Frequency>3)return false;
  if(Snow<0||Snow>2||Radius<54||Radius>78||Blur<1||Blur>34||Tint<0||Tint>160||Gap<0||Gap>34||Bend<0||Bend>100||Curve<5||Curve>44)return false;
  foreach(int m in Behavior)if(m<0||m>3)return false;
  return true;
 }
 public WorldPreset Copy(){
  var c=(WorldPreset)MemberwiseClone();c.Behavior=(int[])Behavior.Clone();return c;
 }
}

// Northern meteorological seasons. Local solar times are deliberately
// approximate when no city was supplied. Use local civil time throughout.
sealed class SkyState {
 public int Season,Weather,Slot;
 public float Day,Warm,Sun;
 public bool Original;
 public static int SeasonAt(DateTime local){return ((local.Month%12)/3+3)%4+1;}
 static float Clamp(double x){return (float)Math.Max(0,Math.Min(1,x));}
 static float Ease(double x){float a=Clamp(x);return a*a*(3-2*a);}
 public static SkyState At(DateTime date,WorldPreset p,int live=0,double rise=-1,double set=-1,bool south=false){
  int season=SeasonAt(date);
  if(south)season=(season+1)%4+1;
  if(p.Season!=0)season=p.Season;
  int key=unchecked(date.Year*371+date.DayOfYear)*8+date.Hour/3;
  int v=new Random(key).Next(100);
  int weather=p.Weather!=0?p.Weather:live!=0?live:
   v<(season==2?68:43)?1:v<74?2:v<92?(season==4?4:3):5;
  if(rise<0||set<=rise||set>24){
   double shift=1.35*Math.Cos((date.DayOfYear-172)*Math.PI/182.625)*(south?-1:1);
   rise=6-shift;set=18+shift;
  }
  int slot=date.Hour*60+date.Minute;
  double hour=p.Clock==1?rise:p.Clock==2?12:p.Clock==3?set:p.Clock==4?0:slot/60.0;
  double edge=Math.Min(hour-rise,set-hour);
  return new SkyState{Season=season,Weather=weather,Original=p.Clock==5,Slot=p.Clock==0?slot:-p.Clock,
   Day=Ease((edge+1.15)/2.65),Warm=1-Ease(Math.Abs(edge)/1.9),Sun=Clamp((hour-rise)/(set-rise))};
 }
 public bool Same(SkyState b){
  return b!=null&&Slot==b.Slot&&Weather==b.Weather&&Season==b.Season&&Day==b.Day&&Warm==b.Warm&&Sun==b.Sun;
 }
 public int Foliage(int color,int n){
  int accent=Season==1?0x90cb71:Season==3?(n==7?0xffc456:0xd36232):Season==4?0xc7e7ee:color;
  return Habitat.Mix(color,accent,Season==1?.27:Season==4?.76:.64);
 }
 public void Light(Bitmap image,int id){
  int w=image.Width,h=image.Height;
  float night=Original?0:1-Day,warm=Original?0:Warm;
  float overcast=Weather==1?0:Weather==2?.55f:Weather==5?.8f:1;
  int top=Habitat.Mix(0x152456,0x52355a,warm);
  int bottom=Habitat.Mix(0x092448,0xff975c,warm);
  int seasonal=Season==1?0x9fedd1:Season==2?0xffda95:Season==3?0xff9345:0xb5daff;
  int alpha=(int)((id==21?29:id==11?63:110)*night+31*overcast+18*warm);
  using(var g=Graphics.FromImage(image)){
   if(id==22){
    // The village is lit by moonlight already. Preserve the amber windows.
    int wash=(int)(warm*45+overcast*21+(Original?0:Day*22));
    if(wash>0)using(var veil=new LinearGradientBrush(new Rectangle(0,-1,w,h+2),
      Habitat.C(warm>.3f?0xe89c7c:0xb4dbff,wash),Habitat.C(0x224c74,3),90f))g.FillRectangle(veil,0,0,w,h);
    return;
   }
   if(Studio.Faces(id)){
    // Leave the animated pose rectangle untouched, including on ultrawide.
    var a=Gaze.Active(image.Size,id);
    for(int side=0;side<2;side++){
     int span=side==0?a.Left:w-a.Right;
     if(span<=0)continue;
     var c=Habitat.C(Habitat.Mix(seasonal,top,night*.83),Math.Min(165,alpha+38));
     using(var veil=new LinearGradientBrush(new Point(side==0?0:w,0),new Point(side==0?span+1:w-span-1,0),c,Color.FromArgb(0,c))){
      // Avoid repeating the opaque end at a fractional boundary next to the pose.
      veil.WrapMode=WrapMode.TileFlipXY;
      g.FillRectangle(veil,side==0?0:w-span,0,span,h);
     }
    }
    return;
   }
   if(alpha>0){
    using(var veil=new LinearGradientBrush(new Rectangle(0,-1,w,h+2),Habitat.C(top,alpha),
     Habitat.C(bottom,(int)(alpha*(.55+.36*warm))),73f))g.FillRectangle(veil,0,0,w,h);
   }
   if(id!=21)using(var hue=new SolidBrush(Habitat.C(seasonal,Season==2?5:14)))g.FillRectangle(hue,0,0,w,h);
   if(Weather==5||Weather==4){
    int opacity=Weather==5?88:28;
    using(var mist=new LinearGradientBrush(new Rectangle(0,-1,w,h+2),Habitat.C(0xe4f2ff,opacity),Habitat.C(0xc9e8ed,8),86f))
     g.FillRectangle(mist,0,0,w,h);
   }
  }
 }
}

struct Bands {
 public readonly float Low,Mid,High;
 public Bands(float l,float m,float h){Low=l;Mid=m;High=h;}
 public float Peak{get{return Math.Max(Low,Math.Max(Mid,High));}}
 public Bands Mix(Bands b){return new Bands(Math.Max(b.Low,Low),Math.Max(b.Mid,Mid),Math.Max(b.High,High));}
 public Bands Scale(float k){return new Bands(Math.Min(1,k*Low),Math.Min(1,k*Mid),Math.Min(1,k*High));}
}
sealed class Pulse {
 public float Level,Beat;
 float average,cool;
 public void UpdateBands(Bands value,float dt){
  float level=value.Peak;
  // Rising edges are relative to the recent volume. Avoid pinning the
  // highlights at full brightness when a mix is already compressed.
  float rise=Math.Max(0,level-average-.065f);
  Beat=Math.Min(1,Math.Max(2.1f*rise,Beat*(float)Math.Exp(-dt*13)));
  average+=(level-average)*(1-(float)Math.Exp(-dt*6));
  Level=level<.004f?0:level;
  if(Beat<.003f)Beat=0;
 }
 public void Update(float peak,float dt,int sensitivity){
  if(float.IsNaN(peak)||peak<.002f)peak=0;
  float value=(float)Math.Sqrt(Math.Min(1,peak*(.4+sensitivity*.042)));
  cool-=dt;
  if(value>.12f&&value>average*1.29f+.045f&&cool<=0){Beat=1;cool=.21f;}
  else Beat*=(float)Math.Exp(-dt*5.6);
  average+=(value-average)*(1-(float)Math.Exp(-dt*2.4));
  Level+=(value-Level)*(1-(float)Math.Exp(-dt*(value>Level?52:8.5)));
  if(Level<.002f)Level=0;
  if(Beat<.002f)Beat=0;
 }
}

sealed class Governor {
 public enum Cause { None, Cpu, ProcessMemory, SystemMemory }
 public Cause Reason{get;private set;}
 int pressure,clear;
 public bool Limited{get;private set;}
 public bool Critical{get;private set;}
 public bool Update(double cpu,long mib,int systemLoad,int targetCpu,int targetRam){
  bool before=Limited,previous=Critical;
  Cause prior=Reason;
  bool memory=mib>=targetRam||systemLoad>=88;
  bool hot=cpu>=targetCpu||memory;
  pressure=hot?Math.Min(4,pressure+1):0;
  clear=cpu<targetCpu*.7&&mib<targetRam*.92&&systemLoad<83?Math.Min(8,clear+1):0;
  if(memory||pressure>=2)Limited=true;
  if(systemLoad>=94||mib>=targetRam*1.3)Critical=true;
  if(clear>=4)Limited=Critical=false;
  else if(systemLoad<90&&mib<targetRam*1.1)Critical=false;
  // Keep the triggering reason visible during the four-sample recovery window.
  if(!Limited)Reason=Cause.None;
  else if(memory)Reason=systemLoad>=94||mib<targetRam?Cause.SystemMemory:Cause.ProcessMemory;
  else if(!Critical&&pressure>=2)Reason=Cause.Cpu;
  return before!=Limited||previous!=Critical||prior!=Reason;
 }
}
