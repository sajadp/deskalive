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
  // Keep the user's theme and tuning. Retire legacy external inputs and
  // simulated seasons, even for an existing profile.
  options.Listen=false;options.City="";
  options.Look.Clock=0;options.Look.Season=2;options.Look.Weather=1;
  options.Look.Behavior=new[]{1,1,1,1,1};
  options.Look.Frequency=2;options.Look.Snow=0;options.Look.Strength=Math.Max(5,options.Look.Strength);
  BuildInspector();RefreshWorld(DateTime.Now);
 }
 void SaveWorld(){
  saveWorldAt=0;options.Manual=manual;options.Eco=low;
  CaptureStyle(options.Look);options.Restorable=true;
  try{WorldOptions.Save(worldFile,options);worldError=false;}catch{worldError=true;}
  if(worldError)LoginText();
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
 void ApplyWorld(Scene s){
  s.Configure(options.Look,daylight);
  s.Eco=Throttle;s.SuppressEffects=loadGuard.Critical;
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
 void ProcessWorld(long now,float dt){
  if(now>=nextClock){
   bool focus=workHours;RefreshWorld(DateTime.Now);if(focus!=workHours)Labels();
   if(Visible)InspectorText();
  }
  SampleResources(now);
 }
 void Rest(){
  HidePowder();priorTime=0;timer.Interval=300;
 }
}
