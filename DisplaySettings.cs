using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Web.Script.Serialization;

// Retain the selected monitor across temporary disconnects. On one display
// the primary profile is always used, without overwriting the saved selection.
sealed class DisplaySettings {
 public int Slot=1;
 public int BeaconDisplay;
 public int[] BeaconX={5000,5000,5000},BeaconY={5000,5000,5000};
 public string[] RugPhotos={"","",""};
 public PointF Beacon(DisplayInfo[] screens,DisplayRole role,Size size,float scale,bool preview){
  int i=(int)role;
  Rectangle bounds=new Rectangle(Point.Empty,size);
  if(role==DisplayRole.Span&&screens.Length>1&&!preview){
   bounds=screens[BeaconIndex(screens.Length)].Bounds;
   var span=DisplayPlan.Desktop(screens);
   bounds.Offset(-span.X,-span.Y);
  }
  return new PointF(bounds.X+InRange(BeaconX[i],bounds.Width,50*scale),
                    bounds.Y+InRange(BeaconY[i],bounds.Height,67*scale));
 }
 public int BeaconIndex(int count){return BeaconDisplay<count?BeaconDisplay:0;}
 static float InRange(int pos,int width,float pad){
  pad=Math.Min(pad,width*.5f);
  return Math.Max(pad,Math.Min(width-pad,width*(pos/10000f)));
 }
 public int[] Themes;
 public int[] RugStyle={0,0,0},RugSize={78,78,78},RugX={5000,5000,5000},RugY={5000,5000,5000};
 static void Grow<T>(ref T[] items,int size,T value){
  int before=items.Length;
  Array.Resize(ref items,size);
  for(int i=before;i<size;i++)items[i]=value;
 }
 public void EnsureSlots(int size){
  if(Themes.Length>=size)return;
  Grow(ref Themes,size,Themes[1]);Grow(ref Photos,size,Photos[1]);Grow(ref RugPhotos,size,"");
  Grow(ref RugStyle,size,0);Grow(ref RugSize,size,78);Grow(ref RugX,size,5000);Grow(ref RugY,size,5000);
  Grow(ref BeaconX,size,5000);Grow(ref BeaconY,size,5000);
 }
 bool Range(int[] v,int lo,int hi){
  return v!=null&&v.Length==Themes.Length&&Array.TrueForAll(v,n=>n>=lo&&n<=hi);
 }
 public string[] Photos;
 public DisplayRole Selected(int count){
  return count>=2&&Slot>=0&&Slot<=count&&Slot<Themes.Length?(DisplayRole)Slot:DisplayRole.Primary;
 }
 public bool Valid(){
  if(Themes==null||Themes.Length<3||Slot<0||Slot>=Themes.Length)return false;
  if(Photos==null||Photos.Length!=Themes.Length||RugPhotos==null||RugPhotos.Length!=Themes.Length)return false;
  if(BeaconDisplay<0||BeaconDisplay>=Themes.Length-1||!Range(BeaconX,0,10000)||!Range(BeaconY,0,10000))return false;
  if(!Range(RugStyle,0,2)||!Range(RugSize,25,95)||!Range(RugX,0,10000)||!Range(RugY,0,10000))return false;
  foreach(int theme in Themes)if(Worlds.Tile(theme)<0)return false;
  return true;
 }
 public static DisplaySettings Load(string file,int theme,string photo,out bool failed){
  failed=false;
  if(file!=null&&File.Exists(file))try{
   if(new FileInfo(file).Length>2097152)throw new InvalidDataException();
   var value=new JavaScriptSerializer().Deserialize<DisplaySettings>(File.ReadAllText(file));
   if(value!=null&&value.Themes!=null)for(int i=0;i<value.Themes.Length;i++)value.Themes[i]=Worlds.Migrate(value.Themes[i]);
   if(value==null||!value.Valid())throw new InvalidDataException();
   return value;
  }catch{failed=true;}
  theme=Worlds.Migrate(theme);
  return new DisplaySettings{Themes=new[]{theme,theme,theme},Photos=new[]{photo,photo,photo}};
 }
 public void Write(string path){
  if(path==null||!Valid())throw new InvalidDataException();
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   var json=new JavaScriptSerializer().Serialize(this);
   if(System.Text.Encoding.UTF8.GetByteCount(json)>2097152)throw new InvalidDataException();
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
 Choice monitorPicker;
 DisplayInfo[] pickerScreens;
 bool pickerPersian,updatingPicker;
 void DisplayControls(){
  for(int i=0;i<displayButtons.Length;i++){
   var role=(DisplayRole)i;
   var button=displayButtons[i];
   Place(button,74+110*i,74,108,42);
   button.Font=Face(13,true);
   button.Click+=delegate{ChooseRole(role);};
  }
  monitorPicker=new Choice(unit){Font=Face(14,true)};
  Place(monitorPicker,74,74,328,42);
  monitorPicker.SelectedIndexChanged+=delegate{
   if(updatingPicker)return;
   if(pickerScreens==displays&&displays.Length>2)ChooseRole((DisplayRole)monitorPicker.SelectedIndex);
   // Restore the real selection when the chosen Span would exceed its budget.
   DisplayLabels();
  };
 }
 string DisplayName(int slot){
  if(slot==0)return T("سرتاسری","Span");
  if(slot==1)return T("نمایشگر اصلی","Primary");
  return T("نمایشگر ","Display ")+slot;
 }
 string PickerLabel(int slot){
  if(slot==0)return T("سرتاسری روی همهٔ نمایشگرها","Span all displays");
  var r=displays[slot-1].Bounds;
  string direction=r.Right<=0?T("چپ","Left"):r.Left>=displays[0].Bounds.Width?T("راست","Right"):
     r.Bottom<=0?T("بالا","Above"):r.Top>=displays[0].Bounds.Height?T("پایین","Below"):"";
  string resolution=r.Width+" × "+r.Height;
  if(fa)resolution="\u200e"+resolution+"\u200e";
  return DisplayName(slot)+"  ·  "+resolution+(direction==""?"":"  ·  "+direction);
 }
 void DisplayLabels(){
  int count=displays==null?0:displays.Length;
  bool dual=count==2;
  tag.Visible=count<2;
  title.Bounds=new Rectangle(U(fa?410:26),U(73),U(294),U(43));
  tag.Left=U(fa?74:484);play.Left=U(fa?23:664);tag.TextAlign=fa?ContentAlignment.MiddleLeft:ContentAlignment.MiddleRight;
  displayButtons[0].Text=T("سرتاسری","Span");
  displayButtons[1].Text=T("اصلی","Primary");
  displayButtons[2].Text=T("دوم","Second");
  for(int i=0;i<displayButtons.Length;i++){
   var b=displayButtons[i];b.Enabled=b.Visible=dual;
   b.Left=U((fa?74:329)+110*i);
   b.Glyph=i==0?Mark.Span:i==1?Mark.One:Mark.Two;
   b.Selected=(int)selected==i;b.Invalidate();
  }
  monitorPicker.Enabled=monitorPicker.Visible=count>2;
  if(count<=2){monitorPicker.CloseMenu();pickerScreens=null;return;}
  updatingPicker=true;
  try{
   if(pickerScreens!=displays||pickerPersian!=fa){
    monitorPicker.CloseMenu();
    pickerScreens=displays;pickerPersian=fa;
    monitorPicker.Left=U(fa?74:329);
    monitorPicker.AccessibleName=T("انتخاب نمایشگر","Select display");
    monitorPicker.RightToLeft=fa?RightToLeft.Yes:RightToLeft.No;
    monitorPicker.Items.Clear();
    for(int i=0;i<=count;i++)monitorPicker.Items.Add(PickerLabel(i));
   }
   monitorPicker.SelectedIndex=(int)selected;
   monitorPicker.Text=monitorPicker.AccessibleDescription=monitorPicker.Items[(int)selected];
   monitorPicker.Invalidate();
  }finally{updatingPicker=false;}
 }
 void InitDisplays(string dir,DisplayInfo[] initial){
  settingsFile=String.IsNullOrEmpty(dir)?null:Path.Combine(dir,"displays.json");
  profiles=DisplaySettings.Load(settingsFile,chosen,photo,out profileError);
  displays=initial;profiles.EnsureSlots(initial.Length+1);
  LoadRole();
 }
 void LoadRole(){
  selected=profiles.Selected(displays.Length);
  // A saved Span can become too large after docking. Keep its settings for later.
  if(selected==DisplayRole.Span&&!DisplayPlan.WithinBudget(DisplayPlan.Desktop(displays).Size))selected=DisplayRole.Primary;
  chosen=profiles.Themes[(int)selected];photo=(chosen==24?profiles.RugPhotos:profiles.Photos)[(int)selected];
  current=Worlds.Tile(chosen);drag=-1;Recall();
 }
 void SaveRole(){
  profiles.Themes[(int)selected]=chosen;
  if(chosen==24)profiles.RugPhotos[(int)selected]=photo;else profiles.Photos[(int)selected]=photo;
  // A legacy single-screen installation without a display profile still
  // writes nothing unless startup or rug settings were chosen.
  if(displays.Length<2&&!File.Exists(settingsFile)){
   for(int i=0;i<3;i++){profiles.Themes[i]=chosen;if(chosen!=24)profiles.Photos[i]=photo;}
   if(chosen!=24)return;
  }
  try{profiles.Write(settingsFile);profileError=false;}
  catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);profileError=true;}
  LoginText();
 }
 void ChooseRole(DisplayRole role){
  if(displays.Length<2||(int)role<0||(int)role>displays.Length||topologyDirty)return;
  if(selected==role){
   if(profiles.Slot!=(int)role){profiles.Slot=(int)role;SaveRole();}
   if(role!=DisplayRole.Span&&issue==AttachmentIssue.SpanBudget){error=false;Labels();}
   return;
  }
  bool changeMode=role==DisplayRole.Span||selected==DisplayRole.Span;
  DisplayPlan[] plan;
  var reason=DisplayPlan.Create(displays,role,out plan);
  if(role==DisplayRole.Span&&reason!=AttachmentIssue.None){
   error=true;issue=reason;Labels();return;
  }
  SaveBook();error=false;profiles.Slot=(int)role;LoadRole();SaveRole();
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
  SaveBook();BindScreens(fresh);displays=fresh;LoadRole();DropDemo();error=false;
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
   var look=LookFor(slot,id);
   var surface=new DisplaySurface(output,id,look.Radius,low);
   surfaces.Add(surface);
   ApplyWorld(surface.Scene);
   SetBeacon(surface.Scene,output.Role,false,true);
   if(Studio.Free(id))surface.Scene.Set(new System.Collections.Generic.List<Point>(),true);
   if(id==11||id==24)SurfacePhoto(surface,look);
  }
 }
}
