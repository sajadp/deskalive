using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Reflection;
class Smoke {
 static void Check(bool state,string text){if(!state)throw new Exception(text);Console.WriteLine(text+" OK");}
 static Bitmap New(Size sz){return new Bitmap(sz.Width,sz.Height,PixelFormat.Format32bppPArgb);}
 static void Crop(){
  // Check 2x scaling against a 1:1 reference sampled with bilinear weights.
  using(var a=New(new Size(960,540)))using(var b=New(new Size(1920,1080))){
   int error=0;
   foreach(int id in new[]{10,20})foreach(int pose in new[]{1,295,589}){
    Gaze.Draw(a,id,pose,false);Gaze.Draw(b,id,pose,false);
    for(int y=30;y<=409;y+=9)for(int x=315;x<645;x+=7){
     Color sample=b.GetPixel(x*2+1,y*2+1);
     int expected=(9*a.GetPixel(x,y).R+3*a.GetPixel(x+1,y).R+3*a.GetPixel(x,y+1).R+a.GetPixel(x+1,y+1).R)/16;
     error=Math.Max(error,Math.Abs(sample.R-expected));
    }
   }
   Check(error<=1,"Full HD pose / reference max channel delta "+error);
  }
 }
 static void LargeDisplay(Size size,float scale){
  var bounds=new Rectangle(Point.Empty,size);
  Check(Gaze.Active(size,10).Top>0&&Gaze.Active(size,20).Top>0,"headroom "+size);
  var points=new List<Point>{new Point(38,32),new Point(size.Width-83,size.Height-70),new Point(size.Width-7,size.Height-70)};
  using(var scene=new Scene(size,scale,13)){
   foreach(int id in new[]{13,14,10,20,11,16,0,21,22,23,24,25,9}){
    scene.Change(id);
    scene.Set(Studio.Free(id)?new List<Point>():points,true);
    var first=scene.Tick(Point.Empty,.04f);
    Check(first==bounds&&scene.Frame.GetPixel(size.Width-1,size.Height-1).A==255,size+" first frame "+id);
    var update=scene.Tick(new Point(size.Width-1,size.Height-1),.05f);
    Check(update.IsEmpty||bounds.Contains(update),"bounded update "+id);
   }
  }
 }
 static void Main(){
  var atBeat=PuffRig.At(.32f,0,0,0);
  var quiet=PuffRig.At(.86f,0,0,0);
  Check(atBeat.Scale>quiet.Scale+.03f && atBeat.Scale<1.07f,"pulse amplitude");
  foreach(int side in new[]{-1,1}){
   float follow=Math.Abs(atBeat.Wrist(side).X-quiet.Wrist(side).X);
   Check(follow>2&&follow<10,"wrist follows pillow "+side);
  }
  using(var scene=new Scene(new Size(960,540),1,13)){
   scene.Set(new List<Point>(),true);
   var mouse=new Point(480,269);
   for(int j=0;j<90;j++)scene.Tick(mouse,.04f);
   int updates=0;
   for(int j=0;j<36;j++)if(!scene.Tick(mouse,.04f).IsEmpty)updates++;
   Check(updates>3&&updates<36,"resting hug renders on bounded cadence");
  }
  Check(Worlds.Ids.Length==12&&new HashSet<int>(Worlds.Ids).Count==12,"twelve themes");
  var sip=SipRig.At(1.6f,1,0,1);
  Check(sip.CupY<-15&&sip.Lean>2&&SipRig.At(1.6f,-1,0,1).Lean<-2,"bear lifts cup and leans towards pointer");
  Crop();
  LargeDisplay(new Size(800,600),1);
  LargeDisplay(new Size(1366,768),1.25f);
  LargeDisplay(new Size(1200,1200),1.5f);
  LargeDisplay(new Size(1080,1920),1.25f);
  LargeDisplay(new Size(2160,3840),2);
  LargeDisplay(new Size(5120,1440),1.5f);
  LargeDisplay(new Size(2560,1440),1.75f);
  LargeDisplay(new Size(3840,1080),1);
  LargeDisplay(new Size(1920,2160),1);
  LargeDisplay(new Size(3440,1440),1);
  LargeDisplay(new Size(3840,2160),1.5f);
  var sz=new Size(960,540);var target=new Point(732,315);
  var pts=new List<Point>{new Point(150,205),new Point(226,205),new Point(150,289),new Point(226,289),new Point(771,355)};
  foreach(int id in new[]{10,13,20,14}){
   var gaze=new Gaze();
   using(var frame=New(sz))using(var land=New(sz)){
    Gaze.Draw(land,id);
    bool blink=false;
    for(int i=0;i<80;i++){
     gaze.Update(frame,land,id,target,.04f,i==0);
     if(gaze.Lid>.95f)blink=true;
    }
    Check(blink&&gaze.Lid==0&&gaze.Grin>.96f,"blink and smile "+id);
    for(int i=0;i<12;i++)gaze.Update(frame,land,id,new Point(260+i,110),.04f,false);
    Check(gaze.Grin<.04f,"release "+id);
   }
  }
  using(var scene=new Scene(sz,1,16)){
   scene.Set(pts,true);
   Check(scene.Links==4,"ice joined");
   var coast=(Coast)typeof(Scene).GetField("coast",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(scene);
   Check(coast.Dry(188,247),"solid ice grid");
   var a=new Polar();var b=new Polar();a.Layout(coast,pts,1,sz);b.Layout(coast,pts,1,sz);
   for(int i=0;i<42;i++){
    a.Render(scene.Frame,scene.Land,coast,new Point(34,70),.05f,1,i==0,false);
    b.Render(scene.Frame,scene.Land,coast,new Point(906,395),.05f,1,i==0,false);
   }
   Check(a.Penguins>0&&a.DolphinPosition==b.DolphinPosition&&Math.Abs(a.BeamAngle-b.BeamAngle)>1,"penguins and independent dolphin / beam");
   foreach(int id in new[]{16,21,11}){
    scene.Change(id);scene.Eco=true;
    if(id==11){
     Color before=scene.Land.GetPixel(112,201);
     scene.Glass(null,28,133,14,false,85,40);
     Check(scene.Land.GetPixel(112,201)!=before&&scene.Land.GetPixel(488,410)==scene.Water.GetPixel(488,410),"lens mask and tint");
    }
    for(int i=0;i<200;i++)scene.Tick(target,.04f);
    var n=scene.Renders;
    for(int i=0;i<100;i++)scene.Tick(target,.04f);
    Check(n==scene.Renders,"Eco settles "+id);
    for(int i=0;i<8;i++)scene.Tick(new Point(120,250),.05f);
    Check(scene.Renders>n,"wakes "+id);
   }
  }
  using(var g=new Garden())using(var f=New(sz))using(var bg=New(sz)){
   Garden.Sky(bg);
   for(int n=0;n<40;n++)g.Render(f,bg,new Point(120,350),.04f,n==0,false);
   int left=g.Bloom;
   for(int n=0;n<40;n++)g.Render(f,bg,new Point(850,400),.04f,false,false);
   Check(left>=0&&g.Bloom>left,"nearest flower changes");
  }
 }
}
