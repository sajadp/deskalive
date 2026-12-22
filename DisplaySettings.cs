using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Web.Script.Serialization;

// Retain the selected dual role across temporary disconnects. On one display
// the primary profile is always used, without overwriting the saved dual mode.
sealed class DisplaySettings {
 public int Slot=1;
 public Design[] Designs=new Design[3];
 public int BeaconDisplay;
 public int[] BeaconX={5000,5000,5000},BeaconY={5000,5000,5000};
 public string[] RugPhotos={"","",""};
 public PointF Beacon(DisplayInfo[] screens,DisplayRole role,Size size,float scale,bool preview){
  int i=(int)role;
  Rectangle bounds=new Rectangle(Point.Empty,size);
  if(role==DisplayRole.Span&&screens.Length==2&&!preview){
   bounds=screens[BeaconDisplay].Bounds;
   var span=DisplayPlan.Desktop(screens);
   bounds.Offset(-span.X,-span.Y);
  }
  return new PointF(bounds.X+InRange(BeaconX[i],bounds.Width,50*scale),
                    bounds.Y+InRange(BeaconY[i],bounds.Height,67*scale));
 }
 static float InRange(int pos,int width,float pad){
  pad=Math.Min(pad,width*.5f);
  return Math.Max(pad,Math.Min(width-pad,width*(pos/10000f)));
 }
 public int[] Themes;
 public int[] RugStyle={0,0,0},RugSize={78,78,78},RugX={5000,5000,5000},RugY={5000,5000,5000};
 static bool Range(int[] v,int lo,int hi){
  return v!=null&&v.Length==3&&Array.TrueForAll(v,n=>n>=lo&&n<=hi);
 }
 public string[] Photos;
 public DisplayRole Selected(int count){
  return count==2?(DisplayRole)Slot:DisplayRole.Primary;
 }
 public bool Valid(){
  if(Designs==null||Designs.Length!=3||Array.Exists(Designs,d=>d!=null&&!d.Valid()))return false;
  if(BeaconDisplay<0||BeaconDisplay>1||!Range(BeaconX,0,10000)||!Range(BeaconY,0,10000)||RugPhotos==null||RugPhotos.Length!=3)return false;
  if(Slot<0||Slot>2||Themes==null||Photos==null||Themes.Length!=3||Photos.Length!=3)return false;
  for(int i=0;i<3;i++)if(Designs[i]!=null&&Designs[i].Theme!=Themes[i])return false;
  if(!Range(RugStyle,0,2)||!Range(RugSize,25,95)||!Range(RugX,0,10000)||!Range(RugY,0,10000))return false;
  foreach(int theme in Themes)if(theme!=20&&Array.IndexOf(Worlds.Ids,theme)<0)return false;
  return true;
 }
 public static DisplaySettings Load(string file,int theme,string photo,out bool failed){
  failed=false;
  if(file!=null&&File.Exists(file))try{
   if(new FileInfo(file).Length>65536)throw new InvalidDataException();
   var value=new JavaScriptSerializer().Deserialize<DisplaySettings>(File.ReadAllText(file));
   if(value==null||!value.Valid())throw new InvalidDataException();
   return value;
  }catch{failed=true;}
  return new DisplaySettings{Themes=new[]{theme,theme,theme},Photos=new[]{photo,photo,photo}};
 }
 public void Write(string path){
  if(path==null||!Valid())throw new InvalidDataException();
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   var json=new JavaScriptSerializer().Serialize(this);
   if(System.Text.Encoding.UTF8.GetByteCount(json)>65536)throw new InvalidDataException();
   File.WriteAllText(tmp,json);
   if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
}
sealed partial class Lagoon {
 readonly Chip[] displayButtons={new Chip(),new Chip(),new Chip()};
 DisplaySettings profiles;
 DisplayInfo[] displays;
 DisplayRole selected;
 string settingsFile;
 bool profileError;
 volatile bool topologyDirty;
 long nextProbe;
 readonly System.Collections.Generic.List<DisplaySurface> surfaces=new System.Collections.Generic.List<DisplaySurface>();
 void DisplayControls(){
  for(int i=0;i<displayButtons.Length;i++){
   var role=(DisplayRole)i;
   var button=displayButtons[i];
   Place(button,74+110*i,74,108,42);
   button.Font=Face(13,true);
   button.Click+=delegate{ChooseRole(role);};
  }
 }
 void DisplayLabels(){
  bool dual=displays!=null&&displays.Length==2;
  tag.Visible=!dual;
  title.Bounds=new Rectangle(U(fa?410:26),U(73),U(294),U(43));
  tag.Left=U(fa?74:496);play.Left=U(fa?23:664);tag.TextAlign=fa?ContentAlignment.MiddleLeft:ContentAlignment.MiddleRight;
  displayButtons[0].Text=T("سرتاسری","Span");
  displayButtons[1].Text=T("اصلی","Primary");
  displayButtons[2].Text=T("دوم","Second");
  for(int i=0;i<displayButtons.Length;i++){
   var b=displayButtons[i];b.Enabled=b.Visible=dual;
   b.Left=U((fa?74:329)+110*i);
   b.Glyph=i==0?Mark.Span:i==1?Mark.One:Mark.Two;
   b.Selected=(int)selected==i;b.Invalidate();
  }
 }
 void InitDisplays(string dir,DisplayInfo[] initial){
  settingsFile=String.IsNullOrEmpty(dir)?null:Path.Combine(dir,"displays.json");
  profiles=DisplaySettings.Load(settingsFile,chosen,photo,out profileError);
  displays=initial;
  LoadRole();
 }
 void LoadRole(){
  selected=profiles.Selected(displays.Length);
  chosen=profiles.Themes[(int)selected];photo=(chosen==24?profiles.RugPhotos:profiles.Photos)[(int)selected];
  LoadDesign();
  current=chosen==20?0:Array.IndexOf(Worlds.Ids,chosen);drag=-1;
 }
 void SaveRole(){
  profiles.Themes[(int)selected]=chosen;
  if(chosen==24)profiles.RugPhotos[(int)selected]=photo;else profiles.Photos[(int)selected]=photo;
  // A legacy single-screen installation without a display profile still
  // writes nothing unless startup or rug settings were chosen.
  if(displays.Length!=2&&!File.Exists(settingsFile)&&profiles.Designs[(int)selected]==null){
   for(int i=0;i<3;i++){profiles.Themes[i]=chosen;if(chosen!=24)profiles.Photos[i]=photo;}
   if(chosen!=24)return;
  }
  try{profiles.Write(settingsFile);profileError=false;}
  catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);profileError=true;}
  LoginText();
 }
 void ChooseRole(DisplayRole role){
  if(displays.Length!=2||topologyDirty)return;
  if(selected==role){
   if(role!=DisplayRole.Span&&issue==AttachmentIssue.SpanBudget){error=false;Labels();}
   return;
  }
  bool changeMode=role==DisplayRole.Span||selected==DisplayRole.Span;
  DisplayPlan[] plan;
  var reason=DisplayPlan.Create(displays,role,out plan);
  if(role==DisplayRole.Span&&reason!=AttachmentIssue.None){
   error=true;issue=reason;Labels();return;
  }
  error=false;profiles.Slot=(int)role;LoadRole();SaveRole();
  DropDemo();
  if(changeMode&&active){
   bool hold=paused;End();paused=hold;Start();
  }
  if(Visible||active)Settings();
  Labels();QueueSave();
 }
 void ReplaceDisplays(DisplayInfo[] fresh){
  if(DisplayInfo.Same(displays,fresh))return;
  bool preview=demo!=null;
  displays=fresh;LoadRole();DropDemo();error=false;
  if(active)Recover();
  if(preview)Preview();
  Labels();
 }
 void ProbeDisplays(long now){
  if(!topologyDirty&&now<nextProbe)return;
  topologyDirty=false;nextProbe=now+5000;
  ReplaceDisplays(DisplayInfo.Capture());
 }
 int ThemeFor(DisplaySurface surface){return surface.Scene.ThemeId;}
 void PrepareSurfaces(DisplayPlan[] plan){
  foreach(var output in plan){
   int slot=(int)output.Role;
   int id=profiles.Themes[slot];
   var style=profiles.Designs[slot];
   var surface=new DisplaySurface(output,id,style==null?radius:style.Radius,low);
   surfaces.Add(surface);
   ApplyWorld(surface.Scene);
   SetBeacon(surface.Scene,output.Role,false,true);
   if(Studio.Free(id))surface.Scene.Set(new System.Collections.Generic.List<Point>(),true);
   if(id==11||id==24){
    try{surface.Scene.Glass(id==24?profiles.RugPhotos[slot]:profiles.Photos[slot],blur.Value,tint.Value,gap.Value,true,bend.Value,curve.Value);}
    catch(Exception ex){
     if(!(ex is IOException||ex is ArgumentException||ex is UnauthorizedAccessException))throw;
     surface.Scene.Glass("",blur.Value,tint.Value,gap.Value,true,bend.Value,curve.Value);
    }
   }
  }
 }
}
