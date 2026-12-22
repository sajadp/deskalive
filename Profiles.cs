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
 public bool Valid(){
  if(Looks==null||Plans==null||Devices==null||Looks.Length!=3||Devices.Length!=3||Plans.Length!=3)return false;
  for(int i=0;i<3;i++){
   if(Looks[i]==null||Looks[i].Length!=26||Plans[i]==null||!Plans[i].Valid()||Devices[i]==null||Devices[i].Length>512)return false;
   for(int k=0;k<26;k++){
    var p=Looks[i][k];if(p!=null&&(p.Theme!=k||!p.Valid()))return false;
   }
  }
  return true;
 }
 public static StyleBook Read(string file){
  if(file!=null&&File.Exists(file))try{
   if(new FileInfo(file).Length>65536)throw new InvalidDataException();
   var b=new JavaScriptSerializer{MaxJsonLength=65536,RecursionLimit=10}.Deserialize<StyleBook>(File.ReadAllText(file));
   if(b!=null&&b.Valid())return b;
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
 static void Swap<TV>(TV[] v){TV a=v[1];v[1]=v[2];v[2]=a;}
 void BindScreens(DisplayInfo[] fresh){
  if(book==null||fresh.Length<1||fresh.Length>2)return;
  if(book.Pin&&fresh[0].Device==book.Devices[2]&&book.Devices[2]!=book.Devices[1]&&
     (fresh.Length==1||fresh[1].Device==book.Devices[1])){
   Swap(book.Looks);Swap(book.Plans);Swap(book.Devices);Swap(lastSlot);
   Swap(profiles.Themes);Swap(profiles.Photos);Swap(profiles.RugPhotos);
   Swap(profiles.BeaconX);Swap(profiles.BeaconY);Swap(profiles.RugX);Swap(profiles.RugY);
   Swap(profiles.RugStyle);Swap(profiles.RugSize);
   if(profiles.Slot!=0)profiles.Slot=3-profiles.Slot;
   profiles.BeaconDisplay=1-profiles.BeaconDisplay;
   try{profiles.Write(settingsFile);WorldOptions.Save(bookFile,book);}catch{profileError=true;}
  }
  if(fresh.Length==2){book.Devices[1]=fresh[0].Device;book.Devices[2]=fresh[1].Device;}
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
   p.Theme=id;p.RugDesign=profiles.RugStyle[slot];p.RugScale=profiles.RugSize[slot];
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
  for(int i=0;i<3;i++){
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
