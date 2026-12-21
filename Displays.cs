using System;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;
using System.IO;
using System.Web.Script.Serialization;

sealed partial class Lagoon {
 sealed class PanelView {
  public Rectangle bounds;
  public int slot;
  public Scene view;
  public Layer window;
  public Point Local(Point p){return new Point(p.X-bounds.X,p.Y-bounds.Y);}
 }
 readonly List<PanelView> panels=new List<PanelView>();
 readonly Chip[] targets={new Chip(),new Chip(),new Chip()};
 int target;
 public sealed class Choices {
  public int Slot;
  public int[] Themes={13,13,13};
  public string[] Photos=new string[3];
 }
 Choices choices=new Choices();
 string choicesFile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DeskAlive","displays.json");
 void SetupTargets(){
  for(int i=0;i<3;i++){
   int slot=i;
   Place(targets[i],29+i*128,72,122,36);
   targets[i].Font=Face(13,true);
   targets[i].Click+=delegate{SelectTarget(slot);};
  }
 }
 void TargetLabels(){
  targets[0].Text=T("پیوسته","Span");
  targets[1].Text=T("نمایشگر اصلی","Primary");
  targets[2].Text=T("نمایشگر دوم","Secondary");
  for(int i=0;i<3;i++){targets[i].Selected=i==target;targets[i].Invalidate();}
 }
 void LoadChoices(){
  for(int i=0;i<3;i++){choices.Themes[i]=chosen;choices.Photos[i]=photo;}
  try{
   if(!File.Exists(choicesFile))return;
   var c=new JavaScriptSerializer().Deserialize<Choices>(File.ReadAllText(choicesFile));
   if(c.Slot<0||c.Slot>2||c.Themes.Length!=3||c.Photos.Length!=3)return;
   foreach(int id in c.Themes)if(id!=20&&Array.IndexOf(Worlds.Ids,id)<0)return;
   choices=c;UseChoice(c.Slot);
  }catch{saveError=true;}
 }
 void Remember(){
  choices.Slot=target;choices.Themes[target]=chosen;choices.Photos[target]=photo;
  try{
   Directory.CreateDirectory(Path.GetDirectoryName(choicesFile));
   var tmp=choicesFile+".tmp";
   File.WriteAllText(tmp,new JavaScriptSerializer().Serialize(choices));
   if(File.Exists(choicesFile))File.Replace(tmp,choicesFile,null);else File.Move(tmp,choicesFile);
  }catch{saveError=true;LoginText();}
 }
 void UseChoice(int slot){
  target=slot;chosen=choices.Themes[slot];photo=choices.Photos[slot];
  current=chosen==20?0:Array.IndexOf(Worlds.Ids,chosen);drag=-1;
 }
 void SelectTarget(int slot){
  if(slot==target)return;
  bool rebuild=active&&(slot==0||target==0);
  UseChoice(slot);Remember();DropDemo();
  if(rebuild){
   bool held=paused;
   End();Start();paused=held;
  }
  Settings();QueueSave();
 }
 bool NeedsIcons(){
  foreach(var panel in panels)if(!Studio.Free(choices.Themes[panel.slot]))return true;
  return false;
 }
 void AddView(Rectangle bounds,int slot,float scale){
  int id=choices.Themes[slot];
  var panel=new PanelView{bounds=bounds,slot=slot,view=new Scene(bounds.Size,scale,id,radius)};
  panels.Add(panel);
  var view=panel.view;
  view.Eco=low;
  if(Studio.Free(id))view.Set(new List<Point>(),true);
  if(id==11){
   try{view.Glass(choices.Photos[slot],blur.Value,tint.Value,gap.Value,true,bend.Value,curve.Value);}
   catch{view.Glass("",blur.Value,tint.Value,gap.Value,true,bend.Value,curve.Value);}
  }
 }
 void AttachViews(float scale){
  if(target==0)AddView(desktop,0,scale);
  else foreach(var screen in Screen.AllScreens)AddView(screen.Bounds,screen.Primary?1:2,scale);
  scene=panels[0].view;
  if(NeedsIcons())Read(true);
  foreach(var panel in panels){
   panel.view.Tick(panel.Local(Cursor.Position),.04f);
   var size=panel.bounds.Size;
   panel.window=new Layer(Host.back,size){Frame=panel.view.Frame};
   panel.window.Attach(panel.bounds.Left-desktop.Left,panel.bounds.Top-desktop.Top);
   panel.window.Blit(new Rectangle(Point.Empty,size));
  }
  layer=panels[0].window;
 }
 bool InvalidView(){
  foreach(var panel in panels)
   if(panel.window.IsDisposed||!panel.window.IsHandleCreated||Host.GetParent(panel.window.Handle)!=Host.back)return true;
  return false;
 }
}
