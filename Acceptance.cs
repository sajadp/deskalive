using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Reflection;
using System.Diagnostics;
class Acceptance {
 static Form app;
 static object Get(string name){
  if(name=="scene"||name=="layer"){
   var items=(System.Collections.IList)Get("surfaces");
   if(items.Count==0)return null;
   return items[0].GetType().GetField(name=="scene"?"Scene":"Window").GetValue(items[0]);
  }
  return app.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(app);
 }
 static void Wait(int ms){var watch=Stopwatch.StartNew();while(watch.ElapsedMilliseconds<ms){Application.DoEvents();System.Threading.Thread.Sleep(10);}}
 static void Check(bool success,string label){Console.WriteLine(label+" "+success);if(!success)throw new Exception(label);}
 static void Snap(string file){
  using(var snap=new Bitmap(app.Width,app.Height)){app.DrawToBitmap(snap,new Rectangle(Point.Empty,app.Size));snap.Save(file+".png");}
 }
 static void Pick(int i){((Button)((Array)Get("tiles")).GetValue(i)).PerformClick();Wait(110);}
 static void ExplorerRefresh(){
  var shell=Get("shell");var scene=Get("scene");
  var field=BindingFlags.NonPublic|BindingFlags.Instance;
  var list=(System.Collections.IList)scene.GetType().GetField("islands",field).GetValue(scene);
  object[] before=new object[list.Count];list.CopyTo(before,0);
  dynamic desktop=shell.GetType().GetField("desktop",field).GetValue(shell);
  desktop.Refresh();
  for(int j=0;j<8;j++){
   Wait(275);
   app.GetType().GetMethod("Read",field).Invoke(app,new object[]{false});
   Check(Object.ReferenceEquals(scene,Get("scene"))&&list.Count==before.Length,"refresh snapshot "+j);
   foreach(object patch in before)if(!list.Contains(patch))throw new Exception("Island was replaced");
  }
  Check(before.Length>0,"existing patches preserved after Explorer refresh");
 }
 static long Count(){var s=Get("scene");return (long)s.GetType().GetField("Renders").GetValue(s);}
 [STAThread]static int Main(string[] args){
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  var original=Environment.CurrentDirectory;
  var temp=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"DeskAlive-UI-"+Guid.NewGuid().ToString("N"))).FullName;
  try{
   var product=Assembly.LoadFrom(Path.GetFullPath("DeskAlive.exe"));
   Environment.CurrentDirectory=temp;
   var screens=product.GetType("DisplayInfo").GetMethod("Capture").Invoke(null,null);
   app=(Form)Activator.CreateInstance(product.GetType("Lagoon"),BindingFlags.NonPublic|BindingFlags.Instance,null,new object[]{false,temp,screens},null);
   app.Opacity=0;app.Show();Wait(300);
   Check(!(bool)Get("active")&&Get("scene")==null,"preview");
   using(var snap=new Bitmap(app.Width,app.Height)){app.DrawToBitmap(snap,new Rectangle(Point.Empty,app.Size));snap.Save("settings.png");}
   var tiles=(Array)Get("tiles");Check(tiles.Length==10,"Gallery");
   Check(!(bool)Get("login"),"startup default off");
   using(var b=new Bitmap(950,540))using(var g=Graphics.FromImage(b)){
    g.Clear(Color.Navy);for(int i=0;i<18;i++)g.FillEllipse(i%2==0?Brushes.DarkTurquoise:Brushes.DarkOrchid,i*84-180,156-i*22,177,177);
    b.Save("custom.png");
   }
   app.GetType().GetField("photo",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(app,Path.GetFullPath("custom.png"));
   for(int i=tiles.Length-1;i>=0;i--){Pick(i);if(i==5)Snap("garden-ui");if(i==3)Snap("polar-ui");Check((int)Get("current")==i,"card "+i);}
   ((Button)Get("girl")).PerformClick();Wait(300);Check((int)Get("chosen")==20,"solo");Snap("girl");
   ((Button)Get("boy")).PerformClick();Wait(300);Snap("boy");
   Pick(2);
   var m=app.GetType().GetMethod("Photo",BindingFlags.NonPublic|BindingFlags.Instance);
   m.Invoke(app,new object[]{Path.GetFullPath("custom.png")});Wait(150);
   Check((string)Get("photo")==Path.GetFullPath("custom.png"),"Glass custom");Snap("glass");
   foreach(string key in new[]{"gap","bend","curve","blur","tint"}){
    Control c=(Control)Get(key);Check(c.Visible,key);
    var field=c.GetType().GetField("Value");field.SetValue(c,18);((Action)c.GetType().GetField("Changed").GetValue(c))();
   }
   Pick(4);Wait(200);Snap("lagoon");
   Pick(1);Wait(150);
   ((Button)Get("language")).PerformClick();
   Check(((Button)Get("go")).Text=="Activate wallpaper","english");
   ((Button)Get("gear")).PerformClick();
   Check(((Button)Get("eco")).Visible&&((Button)Get("balanced")).Visible,"energy settings");
   ((Button)Get("eco")).PerformClick();Check((bool)Get("low"),"eco");
   ((Button)Get("balanced")).PerformClick();Check(!(bool)Get("low"),"balanced");
   ((Button)Get("back")).PerformClick();
   Check(((Button)tiles.GetValue(7)).Visible,"return to gallery");
   Snap("english");
   Check(!(bool)Get("active")&&Get("scene")==null,"no wallpaper attached");
   if(args.Length==1&&args[0]=="--live"){
    if(Process.GetProcessesByName("GlowLagoon").Length+Process.GetProcessesByName("DeskAlive").Length>0)throw new InvalidOperationException("Another copy is active");
    Pick(3);((Button)Get("go")).PerformClick();Wait(300);
    Check((bool)Get("active")&&!app.Visible&&((NotifyIcon)Get("tray")).Visible,"live attachment");
    var layer=(Form)Get("layer");
    Check(layer.IsHandleCreated&&Get("shell")!=null,"native layer");
    Check(layer.ClientSize==Screen.PrimaryScreen.Bounds.Size,"full desktop size");
    var host=product.GetType("Host");
    if((bool)host.GetField("raised").GetValue(null)){
     var flags=(int)host.GetMethod("Style").Invoke(null,new object[]{layer.Handle,-20});
     Check((flags&0x80000)!=0,"layered child on raised desktop");
    }
    ((ToolStripMenuItem)Get("open")).PerformClick();Wait(200);
    foreach(int i in new[]{5,2,0,1,6,7,8,9,4,3}){Pick(i);Wait(180);Check((bool)Get("active")&&Get("scene")!=null,"live switch "+i);}
    ExplorerRefresh();Pick(4);Wait(500);ExplorerRefresh();
    ((ToolStripMenuItem)Get("pause")).PerformClick();long frames=Count();Wait(380);
    Check((bool)Get("paused")&&Count()==frames,"pause");
    ((ToolStripMenuItem)Get("pause")).PerformClick();
    Check(!(bool)Get("paused"),"resume");
    ((ToolStripMenuItem)Get("stop")).PerformClick();Wait(180);
    Check(layer.IsDisposed&&!(bool)Get("active")&&Get("scene")==null,"deactivate");
   }
   ((Button)Get("exit")).PerformClick();return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}
  finally{
   if(app!=null&&!app.IsDisposed)((Button)Get("exit")).PerformClick();
   Environment.CurrentDirectory=original;
   Directory.Delete(temp,true);
  }
 }
}
