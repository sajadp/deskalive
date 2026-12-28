using System;
using System.Drawing;
using System.IO;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Windows.Forms;

sealed class DayPlan {
 public bool Enabled;
 public int[] Minutes={0,420,720,1020,1200},Themes={0,21,9,16,25};
 public bool Valid(){
  if(Minutes==null||Themes==null||Minutes.Length!=5||Themes.Length!=5)return false;
  var used=new HashSet<int>();
  for(int i=0;i<5;i++)if(!used.Add(Minutes[i])||Minutes[i]<0||Minutes[i]>=1440||Array.IndexOf(Worlds.Ids,Themes[i])<0)return false;
  return true;
 }
 public int At(int minute){
  int best=1441,id=0;
  for(int i=0;i<5;i++){
   int elapsed=(1440+minute-Minutes[i])%1440;
   if(elapsed<best){best=elapsed;id=i;}
  }
  return id;
 }
}
sealed class StyleBook {
 public WorldPreset[][] Looks={new WorldPreset[26],new WorldPreset[26],new WorldPreset[26]};
 public DayPlan[] Plans={new DayPlan(),new DayPlan(),new DayPlan()};
 public string[] Devices={"","",""};
 public bool Pin,Companion,DarkMode;
 public bool CursorBuddy,CursorEffects=true;
 public int CursorSpecies,CursorSize=100;
 public bool Valid(){
  if(Looks==null||Plans==null||Devices==null||Looks.Length<3||Devices.Length!=Looks.Length||Plans.Length!=Looks.Length)return false;
  for(int i=0;i<Looks.Length;i++){
   if(Looks[i]==null||Looks[i].Length!=26||Plans[i]==null||!Plans[i].Valid()||Devices[i]==null||Devices[i].Length>512)return false;
   for(int k=0;k<26;k++){
    var p=Looks[i][k];if(p!=null&&(p.Theme!=k||!p.Valid()))return false;
   }
  }
  return true;
 }
 public static StyleBook Read(string file){
  if(file!=null&&File.Exists(file))try{
   if(new FileInfo(file).Length>2097152)throw new InvalidDataException();
   var b=new JavaScriptSerializer{MaxJsonLength=2097152,RecursionLimit=10}.Deserialize<StyleBook>(File.ReadAllText(file));
   if(b!=null&&b.Plans!=null&&b.Looks!=null){
    foreach(var plan in b.Plans)if(plan!=null&&plan.Themes!=null)
     for(int i=0;i<plan.Themes.Length;i++)plan.Themes[i]=Worlds.Migrate(plan.Themes[i]);
    foreach(var row in b.Looks)if(row!=null&&row.Length==26)row[22]=null;
   }
   if(b!=null&&b.Valid()){
    if(b.CursorSpecies<0||b.CursorSpecies>=PetRig.Count)b.CursorSpecies=0;
    b.CursorSize=Math.Max(65,Math.Min(145,b.CursorSize));return b;
   }
  }catch(Exception){}
  return new StyleBook();
 }
}
sealed partial class Lagoon {
 readonly Chip workshop=new Chip();
 bool editing;
 StyleBook book;
 string bookFile;
 long nextSchedule;
 int[] lastSlot={-1,-1,-1};
 void InitProfiles(string dir){
  if(!String.IsNullOrEmpty(dir))bookFile=Path.Combine(dir,"studio-v1.json");
  if(login)CaptureStyle(options.Look);
  book=StyleBook.Read(bookFile);ApplyAppearance();
  BindScreens(displays);LoadRole();
 }
 static void Swap<TV>(TV[] v,int a,int b){TV tmp=v[a];v[a]=v[b];v[b]=tmp;}
 void SwapScreens(int a,int b){
  Swap(book.Looks,a,b);Swap(book.Plans,a,b);Swap(book.Devices,a,b);Swap(lastSlot,a,b);
  Swap(profiles.Themes,a,b);Swap(profiles.Photos,a,b);Swap(profiles.RugPhotos,a,b);
  Swap(profiles.BeaconX,a,b);Swap(profiles.BeaconY,a,b);Swap(profiles.RugX,a,b);Swap(profiles.RugY,a,b);
  Swap(profiles.RugStyle,a,b);Swap(profiles.RugSize,a,b);
  if(profiles.Slot==a||profiles.Slot==b)profiles.Slot=a+b-profiles.Slot;
  int side=profiles.BeaconDisplay+1;
  if(side==a||side==b)profiles.BeaconDisplay=a+b-side-1;
 }
 void EnsureScreens(int length){
  profiles.EnsureSlots(length);
  int start=book.Devices.Length;
  if(start<length){
   Array.Resize(ref book.Looks,length);Array.Resize(ref book.Plans,length);Array.Resize(ref book.Devices,length);
   for(int i=start;i<length;i++){
    book.Looks[i]=new WorldPreset[26];book.Plans[i]=new DayPlan();book.Devices[i]="";
   }
  }
  start=lastSlot.Length;
  Array.Resize(ref lastSlot,length);
  for(int i=start;i<length;i++)lastSlot[i]=-1;
 }
 void BindScreens(DisplayInfo[] fresh){
  if(book==null||fresh.Length<1)return;
  EnsureScreens(Math.Max(fresh.Length+1,Math.Max(book.Devices.Length,profiles.Themes.Length)));
  bool moved=false;
  if(book.Pin){
   // Match known monitors before assigning any new device. Each exchange
   // moves the full profile, including its schedule and selected state.
   for(int i=1;i<=fresh.Length;i++){
    string id=fresh[i-1].Device;
    if(String.IsNullOrEmpty(id))continue;
    int j=Array.IndexOf(book.Devices,id,1);
    if(j>0&&j!=i){SwapScreens(i,j);moved=true;}
   }
   // Keep unplugged pinned devices in inactive slots, even when a new
   // monitor replaces one of them without changing the screen count.
   for(int i=1;i<=fresh.Length;i++){
    if(book.Devices[i]==""||book.Devices[i]==fresh[i-1].Device)continue;
    int spare=Array.IndexOf(book.Devices,"",fresh.Length+1);
    if(spare<0){
     spare=book.Devices.Length;
     EnsureScreens(spare+1);
    }
    SwapScreens(i,spare);moved=true;
   }
  }
  for(int i=1;i<=fresh.Length;i++)book.Devices[i]=fresh[i-1].Device??"";
  if(moved&&settingsFile!=null&&bookFile!=null){
   try{profiles.Write(settingsFile);WorldOptions.Save(bookFile,book);}catch{profileError=true;}
  }
  nextSchedule=0;
 }
 void Remember(){
  if(book==null)return;
  int i=(int)selected;var p=options.Look;
  CaptureStyle(p);
  p.RugDesign=profiles.RugStyle[i];p.RugScale=profiles.RugSize[i];p.RugLeft=profiles.RugX[i];p.RugTop=profiles.RugY[i];
  p.BeaconLeft=profiles.BeaconX[i];p.BeaconTop=profiles.BeaconY[i];
  book.Looks[i][chosen]=p;
 }
 void SaveBook(){
  if(book==null||bookFile==null)return;
  Remember();
  try{if(!book.Valid())throw new InvalidDataException();WorldOptions.Save(bookFile,book);}
  catch{profileError=true;LoginText();}
 }
 WorldPreset LookFor(int slot,int id){
  if(book==null)return options.Look;
  var p=book.Looks[slot][id];
  if(p==null){
   // Inherit legacy values when migrating a role, without sharing mutable references.
   p=new WorldPreset{Theme=id,Weather=1,Wind=options.Look.Wind,SnowDensity=options.Look.SnowDensity};
   if(options.Look.Theme==id&&slot==(int)selected)p=options.Look.Copy();
   p.Theme=id;if(id==0&&options.Look.Theme!=0)p.Season=2;
   p.RugDesign=profiles.RugStyle[slot];p.RugScale=profiles.RugSize[slot];
   p.RugLeft=profiles.RugX[slot];p.RugTop=profiles.RugY[slot];
   p.BeaconLeft=profiles.BeaconX[slot];p.BeaconTop=profiles.BeaconY[slot];
   book.Looks[slot][id]=p;
  }
  return p;
 }
 void Recall(){
  if(book==null)return;
  options.Look=LookFor((int)selected,chosen);
  SetStyleValues(options.Look);RefreshWorld(DateTime.Now);
 }
 void ApplyPreset(WorldPreset value){
  if(value==null||!value.Valid())throw new InvalidDataException();
  Remember();int slot=(int)selected;
  var p=value.Copy();book.Looks[slot][p.Theme]=p;
  if(p.Theme==24){
   profiles.RugStyle[slot]=p.RugDesign;profiles.RugSize[slot]=p.RugScale;
   profiles.RugX[slot]=p.RugLeft;profiles.RugY[slot]=p.RugTop;
  }
  if(p.Theme==16){profiles.BeaconX[slot]=p.BeaconLeft;profiles.BeaconY[slot]=p.BeaconTop;}
  profiles.Themes[slot]=p.Theme;LoadRole();
  if(p.Theme==11&&photo==null)photo="";
  SaveRole();if(p.Theme==16)StoreRug();UpdateStyle(true);Labels();QueueSave();SaveWorld();
 }
 void RunSchedule(long now,DateTime local){
  if(book==null||now<nextSchedule||topologyDirty)return;
  nextSchedule=now+5000;
  for(int i=0;i<=displays.Length;i++){
   if(selected==DisplayRole.Span?i!=0:i==0||i>displays.Length)continue;
   var plan=book.Plans[i];
   if(!plan.Enabled){lastSlot[i]=-1;continue;}
   int n=plan.At(local.Hour*60+local.Minute);
   if(n==lastSlot[i])continue;
   lastSlot[i]=n;
   int id=plan.Themes[n];
   if(profiles.Themes[i]==id)continue;
   Remember();
   profiles.Themes[i]=id;
   foreach(var s in surfaces)if((int)s.Plan.Role==i&&s.Exposed&&!loadGuard.Critical)s.BeginFade();
   if(i==(int)selected){
    LoadRole();UpdateStyle(true);Labels();QueueSave();SaveWorld();
   }else{
    foreach(var s in surfaces)if((int)s.Plan.Role==i){
     var p=LookFor(i,id);
     s.Scene.Margin=p.Radius;s.Scene.Change(id);
     ApplyWorld(s.Scene);SetBeacon(s.Scene,s.Plan.Role,false,true);
     if(id==11||id==24)SurfacePhoto(s,p);
     if(Studio.Free(id))s.Scene.Set(new List<Point>(),true);
    }
    if(active&&shell!=null&&NeedsIcons(false))Read(true);
    SyncRugs();
   }
   try{profiles.Write(settingsFile);}catch{profileError=true;}
  }
 }
 void SurfacePhoto(DisplaySurface s,WorldPreset p){
  int i=(int)s.Plan.Role;
  string file=(s.Scene.ThemeId==24?profiles.RugPhotos:profiles.Photos)[i];
  try{s.Scene.Glass(file,p.Blur,p.Tint,p.Gap,true,p.Bend,p.Curve);}
  catch(Exception ex){
   if(!(ex is IOException||ex is ArgumentException||ex is UnauthorizedAccessException))throw;
   s.Scene.Glass("",p.Blur,p.Tint,p.Gap,true,p.Bend,p.Curve);
  }
 }
}
