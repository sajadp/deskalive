using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
class RevisionTests {
 public static void Check(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("REV "+name+" OK");}
 static void Reject(string data){
  try{Design.Parse(data);}catch(Exception){return;}
  throw new Exception("accepted malformed design");
 }
 sealed class Gateway:HttpMessageHandler {
  public bool flagged;
  public int requests;
  protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r,CancellationToken stop){
   requests++;
   string json;
   if(r.Method==HttpMethod.Get){
    Check(r.Headers.Authorization==null&&r.RequestUri.Host=="raw.githubusercontent.com","catalog receives no key");
    json=File.ReadAllText("gallery-v1.json");
   }else{
    string body=r.Content.ReadAsStringAsync().Result;
    if(r.RequestUri.Host!="api.openai.com"||r.Headers.Authorization.Parameter!="dummy-token"||body.Contains("dummy-token"))throw new Exception("bad request");
    if(r.RequestUri.AbsolutePath=="/v1/moderations")
     json=new JavaScriptSerializer().Serialize(new {results=new[]{new {flagged=flagged}}});
    else{
     if(!body.Contains("json_schema")||r.RequestUri.AbsolutePath!="/v1/chat/completions")throw new Exception("bad schema");
     var j=new JavaScriptSerializer();
     string payload=j.Serialize(new {Theme=25,Clock=0,Season=0,Weather=1,Strength=50,Palette=3,Radius=68,Wind=0,SnowDensity=50,Event=0});
     json=j.Serialize(new {choices=new[]{new {finish_reason="stop",message=new {content=payload}}}});
    }
   }
   return Task.FromResult(new HttpResponseMessage{Content=new StringContent(json,Encoding.UTF8,"application/json")});
  }
 }
 static void Gallery(string dir){
  var handler=new Gateway();
  using(var client=new HttpClient(handler)){
   var stop=CancellationToken.None;
   var item=Design.Create(client,"شب آبی","آزمایش","private text","dummy-token",stop).GetAwaiter().GetResult();
   Check(item.Theme==25&&handler.requests==2,"mock moderation then structured generation");
   string target=Uri.UnescapeDataString(item.Submission());
   Check(target.Contains("شب آبی")&&!target.Contains("dummy-token")&&!target.Contains("private text"),"public draft redaction");
   var items=Design.Download(client,stop).GetAwaiter().GetResult();
   Check(items.Count>0,"valid catalog");
   handler.flagged=true;
   bool refused=false;
   try{Design.Create(client,"Blue","Artist","private text","dummy-token",stop).GetAwaiter().GetResult();}
   catch(InvalidOperationException ex){refused=ex.Message=="moderation";}
   Check(refused&&handler.requests==4,"flagged requests stop before generation");
   string path=Path.Combine(dir,"gallery-cache.json");
   items.Add(item);Design.Write(path,items);
   Check(Design.Read(path).Count==items.Count,"UTF8 cache round trip");
   var valid=File.ReadAllText(path);
   Reject(valid.Replace("\"Theme\":25","\"Theme\":11"));
   Reject(valid.Replace("\"Strength\":50","\"Strength\":500"));
   Reject(valid.Replace("\"Theme\":25","\"Theme\":25,\"url\":\"unsafe\""));
   Reject(valid.Replace("شب آبی","sk-unsafe"));Reject("[null]");Reject(new string(' ',65537));
   Check(true,"unexpected fields, private labels, excessive values and size rejected");
  }
 }
 static DisplayInfo[] Dual(){
  return new[]{new DisplayInfo("A",new Rectangle(0,0,1920,1080),true,96),
    new DisplayInfo("B",new Rectangle(-2560,-200,2560,1440),false,144)};
 }
 static void Models(){
  var settings=new DisplaySettings();var screens=Dual();
  var pt=settings.Beacon(screens,DisplayRole.Span,new Size(4480,1440),1,false);
  Check(pt.X==3520&&pt.Y==740,"span beacon primary with negative origin");
  settings.BeaconDisplay=1;
  Check(settings.Beacon(screens,DisplayRole.Span,new Size(4480,1440),1,false).X==1280,"span second panel");
  screens[1]=new DisplayInfo("B",new Rectangle(0,-1080,1920,1080),false,96);
  Check(settings.Beacon(screens,DisplayRole.Span,new Size(1920,2160),1,false).Y==540,"vertical span");
  var a=new List<Point>{new Point(40,30),new Point(120,31)};
  var icons=new IconSnapshot();var none=new List<Point>();var half=new List<Point>{a[0]};
  Check(icons.Accept(a,true,0)&&!icons.Accept(none,false,200)&&!icons.Accept(a,false,300)&&
   !icons.Accept(half,false,500)&&!icons.Accept(a,false,800)&&!icons.Accept(half,false,1100)&&icons.Accept(half,false,2000)&&
   !icons.Accept(none,false,2200)&&icons.Accept(none,false,3900),"ignore Explorer churn but accept persistent removals");
  using(var s=new Scene(new Size(800,450),1,16)){
   s.polar.Move(new PointF(200,200),true);s.Set(a,true);s.Tick(Point.Empty,.04f);
   s.polar.Move(new PointF(600,200),false);
   for(int i=0;i<8;i++)s.Tick(Point.Empty,.05f);
   var m=s.polar.Center;Check(m.X>200&&m.X<600&&m.Y<200,"animated lighthouse lift");
   for(int i=0;i<24;i++)s.Tick(Point.Empty,.05f);
   Check(s.polar.Center==new PointF(600,200),"lighthouse settled");
  }
  using(var aurora=new Aurora(new Size(5120,1440))){
   var sz=aurora.Resolution;
   Check(sz.Width>=2300&&sz.Height>=410&&sz.Width*sz.Height<=1150000,"panoramic aurora field budget");
  }
  using(var aa=new Aurora(new Size(640,360)))using(var ab=new Aurora(new Size(640,360)))
  using(var light=new Bitmap(640,360))using(var quiet=new Bitmap(640,360)){
   aa.Draw(light,Point.Empty,.05f,true,false,1);ab.Draw(quiet,Point.Empty,.05f,true,false,0);
   float delta=0;for(int y=4;y<250;y+=5)for(int x=4;x<640;x+=5)delta+=light.GetPixel(x,y).GetBrightness()-quiet.GetPixel(x,y).GetBrightness();
   Check(delta>10&&new WorldOptions().Audio==2,"pulse brightens rear curtain, both meters default");
  }
  using(var s=new Scene(new Size(640,360),1,21)){
   s.Set(none,true);var p=new WorldPreset{Theme=21,Weather=1};
   var garden=((Studio)typeof(Scene).GetField("studio",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(s)).garden;
   foreach(int hour in new[]{12,0}){
    s.Configure(p,SkyState.At(new DateTime(2026,4,10,hour,0,0),p));
    for(int j=0;j<16;j++)s.Tick(new Point(100,120),.05f);
    float x=garden.Leader.X;
    for(int j=0;j<23;j++)s.Tick(new Point(530,120),.05f);
    Check(garden.Leader.X>x+120&&garden.Followers==(hour==12?3:5),"garden chase at hour "+hour);
   }
  }
 }
 [STAThread]static int Main(){
  string dir=Path.Combine(Path.GetTempPath(),"DeskAlive-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
  try{
   Models();Gallery(Path.Combine(dir,"DeskAlive"));
   Application.EnableVisualStyles();
   using(var form=new Lagoon(false,dir,Dual()))form.ExerciseGallery();
   using(var form=new Lagoon(false,dir,Dual()))form.RestoredGallery();
   return 0;
  }catch(Exception ex){Console.WriteLine(ex);return 1;}
  finally{Directory.Delete(dir,true);}
 }
}
sealed partial class Lagoon{
 internal void ExerciseGallery(){
  ShowInTaskbar=false;Opacity=0;Show();timer.Stop();Preview();
  RevisionTests.Check(community.Visible&&autostart.Visible&&!community.Bounds.IntersectsWith(library.Bounds),"startup and gallery discoverable");
  BeginInvoke((Action)delegate{
   foreach(Form f in Application.OpenForms)if(f!=this&&f.Modal){
    f.Opacity=0;
    foreach(Control c in f.Controls)if(c is ListBox){var list=(ListBox)c;list.SelectedIndex=list.Items.Count-1;}
    var selectButton=(Button)f.Controls["UseDesign"];
    if(selectButton.Enabled)selectButton.PerformClick();else f.DialogResult=DialogResult.Cancel;
    break;
   }
  });
  community.PerformClick();
  RevisionTests.Check(chosen==25&&profiles.Designs[1]!=null&&profiles.Designs[2]==null,"cached gallery selects one monitor");
  ChooseRole(DisplayRole.Secondary);Pick(8,24);
  RevisionTests.Check(windows.Visible&&choose.Visible,"rug desktop source controls");
  ChooseRole(DisplayRole.Primary);Close();
 }
 internal void RestoredGallery(){
  RevisionTests.Check(chosen==25&&profiles.Designs[1]!=null&&profiles.Designs[1].Palette==3&&profiles.Themes[2]==24,"custom per-screen styles persist");
 }
}
