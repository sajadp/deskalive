using System;
using System.Drawing;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.IO;

sealed partial class Lagoon {
 readonly Governor loadGuard=new Governor();
 WorldOptions options=new WorldOptions();
 SkyState daylight;
 string worldFile;
 bool testMode,workHours,worldError;
 long nextClock,saveWorldAt;
 int memLoad;
 long memoryMiB;
 double cpuPercent;
 double renderMs;
 [StructLayout(LayoutKind.Sequential)] struct MemoryInfo{
  public uint Size,Load;public ulong Physical,Available,PageFile,FreePage,Virtual,FreeVirtual,Extended;
 }
 [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MemoryInfo data);
 void InitWorld(string folder,bool sandbox){
  testMode=sandbox;

  if(!String.IsNullOrEmpty(folder)){
   worldFile=Path.Combine(folder,"world-v1.json");
   if(File.Exists(worldFile)){
    options=WorldOptions.Load(worldFile);
    if(!login){manual=options.Manual;low=options.Eco;}
    if(options.Restorable&&!login){
     SetStyleValues(options.Look);
     if(displays.Length==1&&!File.Exists(settingsFile)){
      for(int i=0;i<3;i++)profiles.Themes[i]=options.Look.Theme;
      LoadRole();
     }
    }
   }
  }
  // No city lookup. Local time supplies the garden calendar.
  options.Listen=false;options.City="";
  options.Look.Weather=1;
  options.Look.Behavior=new[]{1,1,1,1,1};
  options.Look.Frequency=2;options.Look.Snow=0;options.Look.Strength=Math.Max(5,options.Look.Strength);
  BuildInspector();RefreshWorld(DateTime.Now);
 }
 void SaveWorld(){
  saveWorldAt=0;options.Manual=manual;options.Eco=low;
  CaptureStyle(options.Look);options.Restorable=true;
  try{WorldOptions.Save(worldFile,options);worldError=false;}catch{worldError=true;}
  SaveBook();if(worldError)LoginText();
 }
 void CaptureStyle(WorldPreset p){
  p.Theme=chosen;p.Radius=padding.Value;p.Blur=blur.Value;p.Tint=tint.Value;p.Gap=gap.Value;p.Bend=bend.Value;p.Curve=curve.Value;
 }
 void SetStyleValues(WorldPreset p){
  radius=padding.Value=p.Radius;blur.Value=p.Blur;tint.Value=p.Tint;gap.Value=p.Gap;bend.Value=p.Bend;curve.Value=p.Curve;
  foreach(var d in new[]{padding,blur,tint,gap,bend,curve})d.Invalidate();
 }
 void ChangedWorld(bool rebuild=true){
  saveWorldAt=clock.ElapsedMilliseconds+400;
  if(rebuild){
   options.Look=options.Look.Copy();RefreshWorld(DateTime.Now);
   if(demo!=null){ApplyWorld(demo);demo.Tick(new Point(art.Width/2,art.Height/2),.04f);art.Invalidate();}
  }
  InspectorText();
 }
 void RefreshWorld(DateTime now){
  workHours=options.Working(now.Hour);
  var sky=SkyState.At(now,options.Look);
  if(!sky.Same(daylight))daylight=sky;
  nextClock=clock.ElapsedMilliseconds+30000;
 }
 bool Throttle{get{return low||workHours||loadGuard.Limited;}}
 string EffectiveMode(){
  if(saver)return T("توقف · ذخیرهٔ باتری","Paused · Battery Saver");
  if(paused)return T("توقف موقت","Paused");
  if(loadGuard.Critical)return T("توقف جلوه‌ها · فشار حافظه","Effects off · Memory pressure");
  if(low)return manual?T("کم‌مصرف · انتخاب شما","Eco · Manual"):T("کم‌مصرف · باتری","Eco · Battery");
  if(loadGuard.Limited){
   if(loadGuard.Reason==Governor.Cause.Cpu)return T("کاهش جلوه‌ها · پردازنده","Reduced · CPU limit");
   if(loadGuard.Reason==Governor.Cause.SystemMemory)return T("کاهش جلوه‌ها · حافظهٔ سیستم","Reduced · System memory");
   return T("کاهش جلوه‌ها · حافظهٔ برنامه","Reduced · App memory");
  }
  if(workHours)return T("کاهش جلوه‌ها · ساعات تمرکز","Reduced · Quiet hours");
  return manual?T("متعادل · انتخاب شما","Balanced · Manual"):T("متعادل · خودکار","Balanced · Auto");
 }
 void ApplyWorld(Scene s){
  var p=options.Look;
  SkyState lighting=daylight;
  if(s!=demo)foreach(var output in surfaces)if(s==output.Scene&&output.Plan.Role!=selected){
   p=LookFor((int)output.Plan.Role,s.ThemeId);
   if(output.Sky==null||output.Look!=p||output.RefreshAt!=nextClock){
    output.Look=p;output.Sky=SkyState.At(DateTime.Now,p);output.RefreshAt=nextClock;
   }
   lighting=output.Sky;break;
  }
  s.Configure(p,lighting);
  s.AudioLevel=s.ThemeId==25?pulse.Level:0;
  s.AudioBeat=s.ThemeId==25?pulse.Beat:0;
  s.Spectrum=s.ThemeId==25?signal:new Bands();
  s.Listening=s.ThemeId==25&&listening&&(outputMeter.Available||inputMeter.Available);
  s.Eco=Throttle;s.SuppressEffects=loadGuard.Critical;
  s.IdleSnow=!Throttle?SnowLimit.Normal:low?SnowLimit.Sleep:loadGuard.Limited?SnowLimit.Guard:SnowLimit.Focus;
 }
 void SampleResources(long now){
  if(now<sampleAfter)return;
  sampleAfter=now+2000;
  try{
   using(var p=Process.GetCurrentProcess()){
    long cpu=(long)p.TotalProcessorTime.TotalMilliseconds;
    cpuPercent=priorTime==0?0:Math.Max(0,(cpu-priorCpu)*100.0/((now-priorTime)*Environment.ProcessorCount));
    memoryMiB=p.WorkingSet64/1048576;
    var info=new MemoryInfo{Size=(uint)Marshal.SizeOf(typeof(MemoryInfo))};
    if(GlobalMemoryStatusEx(ref info))memLoad=(int)info.Load;
    bool change=loadGuard.Update(cpuPercent,memoryMiB,memLoad,options.Cpu,options.Ram);
    if(Visible){
     resources.Text="CPU  "+(priorTime==0?"…":cpuPercent.ToString("0.0")+"%")+"     RAM  "+memoryMiB+" MiB";
     if(page==1)PerformanceText();
    }
    priorCpu=cpu;priorTime=now;
    if(change)Labels();
   }
  }catch(System.ComponentModel.Win32Exception){resources.Text="";}
 }
 readonly AudioMeter outputMeter=new AudioMeter(),inputMeter=new AudioMeter();
 Pulse pulse=new Pulse();
 bool listening;
 Bands signal;
 long nextSignal;
 void CloseMeters(){
  if(!listening)return;
  inputMeter.Dispose();outputMeter.Dispose();pulse=new Pulse();listening=false;
  signal=new Bands();nextSignal=0;
 }
 void Listen(long now,float dt){
  bool needs=Visible&&WindowState!=FormWindowState.Minimized&&demo!=null&&demo.ThemeId==25;
  foreach(var s in surfaces)if(s.Exposed&&s.Scene.ThemeId==25)needs=true;
  if(!needs||options.Audio==0||testMode||loadGuard.Critical){CloseMeters();return;}
  listening=true;
  Bands played=options.Audio==3?new Bands():outputMeter.Sample(1);
  Bands room=options.Audio>=2?inputMeter.Sample(2):new Bands();
  signal=played.Mix(room).Scale(.17f+options.Gain*.015f);
  pulse.UpdateBands(signal,dt);
  if(Visible&&chosen==25&&now>=nextSignal){
   nextSignal=now+80;
   equalizer.Value=signal;equalizer.Invalidate();
   string label;
   if(options.Audio!=3&&!outputMeter.Available)label=T("خروجی ویندوز در دسترس نیست","Windows audio unavailable");
   else if(options.Audio>=2&&!inputMeter.Available)label=T("میکروفون در دسترس نیست","Microphone unavailable");
   else if(outputMeter.PeakOnly||inputMeter.PeakOnly)label=T("فقط بلندی صدا در دسترس است","Volume only on this device");
   else label=T("بم، میانی، زیر  ·  پردازش محلی","Bass, mid, treble  ·  Local only");
   if(tip.Text!=label)tip.Text=label;
  }
 }
 void ProcessWorld(long now,float dt){
  Listen(now,dt);
  if(now>=nextClock){
   bool focus=workHours;RefreshWorld(DateTime.Now);if(focus!=workHours)Labels();
   if(Visible){InspectorText();if(chosen==21||chosen==0)ExtraLabels();}
  }
  SampleResources(now);
 }
 void Rest(){
  CloseMeters();HidePowder();if(!BuddyEnabled||paused||saver||locked||sleep)priorTime=0;timer.Interval=pet==null?(active&&!paused&&!saver?170:300):Throttle?90:45;
 }
}
