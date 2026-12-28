using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Threading;
using System.Web.Script.Serialization;
using System.Collections.Generic;
static class StudioTests {
 internal static void Check(bool value,string msg){
  if(!value)throw new Exception(msg);
  Console.WriteLine("STUDIO "+msg+" OK");
 }
 static void Reject(Action action){
  try{action();}catch(InvalidDataException){return;}
  throw new Exception("Invalid input accepted");
 }
 sealed class Fixture:System.Net.Http.HttpMessageHandler {
  public byte[] Data;
  protected override System.Threading.Tasks.Task<System.Net.Http.HttpResponseMessage> SendAsync(System.Net.Http.HttpRequestMessage request,CancellationToken token){
   if(request.RequestUri.AbsoluteUri!=Gallery.Feed||request.Method.Method!="GET")throw new InvalidOperationException();
   return System.Threading.Tasks.Task.FromResult(new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.OK){Content=new System.Net.Http.ByteArrayContent(Data)});
  }
 }
 static void Security(string path){
  var data=Gallery.Resource("gallery");
  var list=Gallery.Offline(path);
  Check(list.Items.Count>=3,"signed built-in gallery");
  Reject(()=>Gallery.Read(data,list.Revision+1));
  foreach(int index in new[]{0,383,400,data.Length-1}){
   data[index]^=8;Reject(()=>Gallery.Read(data,1));data[index]^=8;
  }
  File.WriteAllBytes(path,new byte[600]);
  Check(Gallery.Offline(path).Revision==list.Revision,"bad cache fallback, tamper and rollback rejection");
  var remote=Gallery.Refresh(path,0,new Fixture{Data=data}).GetAwaiter().GetResult();
  Check(remote.Revision==list.Revision&&File.ReadAllBytes(path).Length==data.Length,"signed update with simulated HTTP response");
  Reject(()=>Gallery.Refresh(path,remote.Revision,new Fixture{Data=new byte[500]}).GetAwaiter().GetResult());
  Check(Gallery.Read(File.ReadAllBytes(path),1).Revision==list.Revision,"invalid response preserves cache");
  var text=new JavaScriptSerializer().Serialize(new WorldPreset());
  foreach(string row in new[]{text.Replace("\"Schema\"","\"schema\""),text.Replace("\"Schema\"","\"\\u0053chema\""),
    text.Replace("\"Schema\":1","\"Schema\":1,\"Schema\":1"),text.Replace("\"Schema\":1","\"Schema\":1,\"Photo\":\"D:/private\""),
    text.Replace("\"Motion\":100","\"Motion\":99999"),text.Replace("[1,1,1,1,1]","[\"1\",1,1,1,1]")})Reject(()=>WorldOptions.Parse(row));
  Check(!Gallery.NameOK("file\u202ecod"),"preset allowlist, ranges and display names");
 }
 static unsafe void Connected(Bitmap image,Kitten cat,bool mirror,int tick,int[] seen,int[] queue){
  // Flood through opaque pixels from the chest. Check actual composed pixels,
  // not only the locations of joints before drawing.
  int w=image.Width,h=image.Height,first=0,end=0,tag=tick+1;
  var data=image.LockBits(new Rectangle(0,0,w,h),System.Drawing.Imaging.ImageLockMode.ReadOnly,image.PixelFormat);
  try{
   int seed=w/2+(int)(h*.68)*w;
   uint* pixels=(uint*)data.Scan0;
   if((pixels[seed]>>24)<90)throw new Exception("Torso missing "+tick);
   seen[seed]=tag;queue[end++]=seed;
   while(first<end){
    int a=queue[first++];
    for(int k=0;k<4;k++){
     int b=a+(k==0?1:k==1?-1:k==2?w:-w);
     if(b<0||b>=seen.Length||seen[b]==tag||(pixels[b]>>24)<90)continue;
     if(k<2&&a/w!=b/w)continue;
     seen[b]=tag;queue[end++]=b;
    }
   }
   for(int i=0;i<4;i++){
    Point paw=cat.PawPixel(i,mirror);bool ok=false;
    for(int y=paw.Y-2;y<=paw.Y+2;y++)for(int x=paw.X-2;x<=paw.X+2;x++)
     if(x>=0&&x<w&&y>=0&&y<h&&seen[x+y*w]==tag)ok=true;
    if(!ok)throw new Exception("Paw "+i+" disconnected at "+tick+" "+paw);
   }
  }finally{image.UnlockBits(data);}
 }
 static void Pet(string root){
  var area=new Rectangle(-1920,0,1920,1040);var win=new Rectangle(-1400,183,850,635);
  foreach(int side in new[]{-1,1}){
   var a=PetPose.At(area,win,side,5,.25f);var b=PetPose.At(area,win,side,9,.25f);
   Check(a.Grip>.99&&a.Y>b.Y&&Math.Abs(a.X+side*a.Rig.Edge*.25f-(side==1?win.Left:win.Right))<1,"edge contact "+side);
   int planted=0;
   for(int j=0;j<4;j++){
    float oldY=0,oldSwing=1;
    for(int k=0;k<300;k++){
     var pose=PetPose.At(area,win,side,4.05f+k*.012f,.25f);
     float swing;var toe=pose.Rig.Contact(j,out swing);
     float wy=pose.Y+.25f*toe.Y;
     if(swing==0&&oldSwing==0){
      if(Math.Abs(wy-oldY)>.02f)throw new Exception("Slipping supporting paw");
      planted++;
     }
     oldY=wy;oldSwing=swing;
    }
   }
   Check(planted>400,"fixed paw anchors across climbing strides "+side);
   Check(Math.Abs(PetPose.At(area,win,side,12.5f,.25f).Y-win.Top)<.01&&PetPose.At(area,win,side,21,.25f).Nap==1,"ledge and taskbar "+side);
  }
  foreach(int d in new[]{152,256,340})foreach(int direction in new[]{-1,1})
  using(var frame=new Bitmap(d,d,System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
  using(var model=new Kitten(frame.Size)){
   var seen=new int[d*d];var queue=new int[d*d];
   for(int k=0;k<528;k++){
    var pose=PetPose.At(area,win,direction,k/24f,d/800f);
    model.Rig=pose.Rig;model.Companion(frame,k/24f,pose.Nap,pose.Grip,direction,pose.Walk,new PointF(.7f,-.4f));
    Connected(frame,model,direction<0,k,seen,queue);
   }
   Check(true,"connected paws, 528 frames at "+d+" direction "+direction);
  }
  foreach(int sign in new[]{1,-1}){
   var rng=new PetDirector(new Random(461+sign));
   var seenActivities=new HashSet<PetDirector.Activity>();
   int count=0;float x=area.Left+area.Width*.68f;
   var prior=PetDirector.Activity.None;
   using(var frame=new Bitmap(192,192,System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
   using(var cat=new Kitten(frame.Size)){
    var seen=new int[192*192];var queue=new int[192*192];
    for(int k=0;k<2600;k++){
     var pose=rng.Advance(area,k<1800?win:Rectangle.Empty,sign,.24f,.08f,x);
     if(rng.Count!=count){
      if(rng.Action==prior)throw new Exception("Repeated activity");
      prior=rng.Action;count=rng.Count;seenActivities.Add(prior);
     }
     if(k>=1800&&rng.Action==PetDirector.Activity.Climb)throw new Exception("No window to climb");
     if(pose.Y>area.Bottom+.1f||pose.X<area.Left||pose.X>area.Right)throw new Exception("Escaped working area");
     x=pose.X;
     if(k%5==0){
      cat.Rig=pose.Rig;cat.Companion(frame,k*.08f,pose.Nap,pose.Grip,sign,pose.Walk,new PointF(.6f,-.2f));
      Connected(frame,cat,sign<0,k,seen,queue);
     }
    }
   }
   Check(seenActivities.Count==6&&count>=20,"all six kitten activities, no repeat or detached paws "+sign);
  }
  using(var image=new Bitmap(256,256,System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
  using(var kitten=new Kitten(image.Size))
  using(var sheet=new Bitmap(1280,335))
  using(var g=Graphics.FromImage(sheet)){
   g.Clear(Color.FromArgb(39,59,86));g.FillRectangle(Brushes.SlateGray,0,290,1280,45);
   int i=0;
   foreach(float time in new float[]{4.3f,7.5f,12,16,21}){
    var p=PetPose.At(area,win,1,time,.32f);
    kitten.Rig=p.Rig;
    kitten.Companion(image,time,p.Nap,p.Grip,1,0,new PointF(1,-1));
    int x=i*256;int bottom=i==0?260:i==1?206:i==2?248:290;
    if(i<2)g.FillRectangle(Brushes.LightSteelBlue,x+176,16,80,274);
    if(i==2)g.FillRectangle(Brushes.LightSteelBlue,x,248,256,42);
    g.DrawImageUnscaled(image,x,bottom-(int)(.82f*256+.32f*(14+23*p.Nap)*(1-p.Grip)));i++;
   }
   if(root!=null)sheet.Save(Path.Combine(root,"poses.png"));
  }
 }
 static void Export(string root,string output){
  foreach(int id in Worlds.Ids){
   using(var source=new ShareScene(new WorldPreset{Theme=id,Weather=1},new Size(360,640),true))
   using(var image=source.Next(20))Check(image.Width==360&&image.GetPixel(20,20).A==255,"portrait "+id);
  }
  var preset=new WorldPreset{Theme=9,Weather=1,Clock=2};
  var file=Path.Combine(root,"demo.png");
  File.WriteAllText(file,"prior");
  try{ShareScene.Export(file,preset,new Size(640,360),0,true,new CancellationToken(true),null);}catch(OperationCanceledException){}
  Check(File.ReadAllText(file)=="prior","cancel preserves destination");
  ShareScene.Export(file,preset,new Size(1920,1080),0,true,CancellationToken.None,null);
  using(var img=Image.FromFile(file))Check(img.Width==1920&&img.Height==1080,"Full HD private PNG");
  if(output!=null){
   File.Copy(file,Path.Combine(output,"Gulf.png"),true);
   ShareScene.Export(Path.Combine(output,"Sample.mp4"),preset,new Size(1080,1080),10,true,CancellationToken.None,null);
  }
 }
 [STAThread]static int Main(string[] args){
  var root=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"DeskAlive080-"+Guid.NewGuid().ToString("N"))).FullName;
  try{
   string output=args.Length==1?Path.GetFullPath(args[0]):null;
   Application.EnableVisualStyles();
   Security(Path.Combine(root,"sample.dag"));Pet(output);Export(root,output);
   var a=new DisplayInfo("A",new Rectangle(0,0,1920,1080),true,96);
   var b=new DisplayInfo("B",new Rectangle(-1440,0,1440,900),false,144);
   using(var app=new Lagoon(false,root,new[]{a,b}))app.VerifyStudio(output);
   using(var app=new Lagoon(false,root,new[]{a,b}))app.VerifyAppearance(true);
   using(var app=new Lagoon(false,root,new[]{a,b}))app.VerifyAppearance(false);
   return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}
  finally{Directory.Delete(root,true);}
 }
}
sealed partial class Lagoon {
 internal void VerifyAppearance(bool dark){
  StudioTests.Check(book.DarkMode==dark&&Palette.Dark==dark&&BackColor==(dark?Color.FromArgb(16,22,31):Color.White),"saved appearance on restart "+dark);
  if(dark)ToggleAppearance();
 }
 internal void CheckLayout(string name){
  foreach(Control a in Controls)if(a.Visible){
   if(!ClientRectangle.Contains(a.Bounds))throw new Exception("Outside "+name+" "+a.Text);
   foreach(Control b in Controls)if(b.Visible&&a!=b&&a.Bounds.IntersectsWith(b.Bounds))
    throw new Exception("Overlap in "+name+" "+a.Text+" ["+a.Bounds+"] and "+b.Text+" ["+b.Bounds+"]");
  }
  foreach(var t in tiles)if(t.BackColor!=Palette.Panel)throw new Exception("wrong tile background");
  StudioTests.Check(true,"layout "+name);
 }
 internal void VerifyStudio(string output){
  Opacity=0;ShowInTaskbar=false;Show();timer.Stop();Preview();
  Console.WriteLine("UI typeface "+family);
  using(var target=new EntryBox(unit,0,1439,0,true)){
   var input=(TextBox)target.Controls[0];
   input.Text="۱۳:۴۸";target.Commit();StudioTests.Check(target.Value==828,"Persian time entry");
   input.Text="24:00";target.Commit();StudioTests.Check(target.Value==828&&input.Text=="13:48","invalid time rollback");
   input.Text="٠٧٣٥";target.Commit();StudioTests.Check(target.Value==455,"Arabic time entry");
  }
  using(var target=new EntryBox(unit,-100,100,14)){
   var input=(TextBox)target.Controls[0];input.Text="-۶۸";target.Commit();
   StudioTests.Check(target.Value==-68,"negative localized value");
   input.Text="105";target.Commit();StudioTests.Check(target.Value==-68,"numeric bounds");
  }
  using(var choice=new Choice(unit)){
   Controls.Add(choice);choice.Items.AddRange(new[]{"A","B","C"});choice.SelectedIndex=0;
   choice.Open();Application.DoEvents();
   var popup=(ContextMenuStrip)typeof(Choice).GetField("menu",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(choice);
   popup.Items[2].PerformClick();popup.Close();
   StudioTests.Check(choice.SelectedIndex==2&&choice.Text=="C","popup commits selected item");
  }
  StudioTests.Check(!book.Companion&&pet==null,"companion disabled by default");
  ApplyPreset(new WorldPreset{Theme=9,Boats=3,Radius=74});
  ChooseRole(DisplayRole.Secondary);
  ApplyPreset(new WorldPreset{Theme=9,Boats=1,Radius=56});
  ChooseRole(DisplayRole.Primary);
  StudioTests.Check(options.Look.Boats==3&&radius==74&&LookFor(2,9).Radius==56,"independent styles");
  book.Pin=true;
  ReplaceDisplays(new[]{new DisplayInfo("B",new Rectangle(0,0,1440,900),true,144),new DisplayInfo("A",new Rectangle(1440,0,1920,1080),false,96)});
  StudioTests.Check(selected==DisplayRole.Secondary&&radius==74&&LookFor(1,9).Boats==1,"monitor pinned after primary swap");
  var plan=book.Plans[2];plan.Enabled=true;
  plan.Minutes[0]=60;
  StudioTests.Check(plan.At(5)==4&&plan.At(420)==1&&plan.At(419)==0,"wrap through midnight and exact boundary");
  RunSchedule(6000,new DateTime(2026,5,1,7,0,0));
  StudioTests.Check(chosen==21&&profiles.Themes[1]==9,"scheduled change selected screen");
  book.Plans[1].Enabled=true;RunSchedule(13000,new DateTime(2026,5,1,20,10,0));
  StudioTests.Check(chosen==25&&profiles.Themes[1]==25,"schedule both screens");
  Pick(Worlds.Tile(9),9);RunSchedule(22000,new DateTime(2026,5,1,20,11,0));
  StudioTests.Check(chosen==9,"manual choice until next boundary");
  StudioTests.Check(!book.DarkMode&&BackColor==Color.White&&Chip.Accent==Color.FromArgb(102,68,219),"light default with original purple");
  var before=demo;int sceneId=chosen;
  foreach(bool dark in new[]{false,true}){
   if(book.DarkMode!=dark)appearance.PerformClick();
   StudioTests.Check(book.DarkMode==dark&&Palette.Dark==dark&&before==demo&&chosen==sceneId,"appearance only "+dark);
   StudioTests.Check(!appearance.Bounds.IntersectsWith(resources.Bounds)&&!appearance.Bounds.IntersectsWith(gear.Bounds),"theme button fits");
   foreach(bool persian in new[]{true,false}){
   string prefix=(dark?"dark-":"light-")+(persian?"fa":"en");
   fa=persian;Labels();Remember();
   CheckLayout(prefix);
   using(var f=new Workshop(this)){
    f.Opacity=0;f.Show();Application.DoEvents();
    for(int n=0;n<4;n++){
     f.Page(n);Application.DoEvents();
     if(output!=null)using(var snap=new Bitmap(f.Width,f.Height)){
      f.DrawToBitmap(snap,new Rectangle(Point.Empty,snap.Size));snap.Save(Path.Combine(output,prefix+n+".png"));
     }
    }
   }
   if(output!=null)using(var snap=new Bitmap(Width,Height)){
    DrawToBitmap(snap,new Rectangle(Point.Empty,snap.Size));snap.Save(Path.Combine(output,prefix+".png"));
   }
   StudioTests.Check(workshop.Visible&&!workshop.Bounds.IntersectsWith(tiles[0].Bounds),"studio pages "+prefix);
   gear.PerformClick();CheckLayout(prefix+" settings");
   if(output!=null)using(var snap=new Bitmap(Width,Height)){
    DrawToBitmap(snap,new Rectangle(Point.Empty,snap.Size));snap.Save(Path.Combine(output,prefix+"-settings.png"));
   }
   back.PerformClick();
   }

  }
  foreach(bool persian in new[]{true,false}){
   fa=persian;string lang=fa?"fa":"en";
   for(int i=0;i<Worlds.Ids.Length;i++){
    Pick(i,Worlds.Ids[i]);CheckLayout(lang+" "+chosen);
    if(output!=null&&chosen==24)using(var snap=new Bitmap(Width,Height)){
     DrawToBitmap(snap,new Rectangle(Point.Empty,snap.Size));snap.Save(Path.Combine(output,"rug-"+lang+".png"));
    }
   }
  }
  Close();
 }
}
