using System;
using System.IO;
using System.Windows.Forms;
class OptionsTest {
 static void Check(bool success,string label){
  if(!success)throw new Exception(label);
  Console.WriteLine(label+" OK");
 }
 [STAThread]static int Main(string[] args){
  try{
   string scratch=Path.GetFullPath("test-"+Guid.NewGuid().ToString("N"));
   Directory.CreateDirectory(scratch);
   // No real Startup directory, registry, nor login event used in this test.
   var store=new Startup(Application.ExecutablePath,scratch,scratch);
   Check(!store.Enabled()&&store.Read()==null,"off");
   store.Enable(new Preferences{Theme=20,Wallpaper=true,Eco=true});
   var result=store.Read();
   Check(result.Theme==20&&result.Eco&&result.Wallpaper,"save / restore");
   store.Write(new Preferences{Theme=11,Photo="C:\\Test\\test.jpg",Bend=40,Gap=13});
   Check(!store.Read().Wallpaper&&store.Read().Bend==40&&store.Read().Photo.EndsWith("test.jpg"),"settings");
   var other=new Startup(Path.Combine(scratch,"notmine.exe"),scratch,scratch);
   Check(!other.Enabled(),"identity");
   try{other.Disable();throw new Exception("foreign shortcut deleted");}catch(IOException){}
   store.Disable();
   Check(!store.Enabled()&&Directory.GetFiles(scratch).Length==0,"remove own shortcut");
   Directory.Delete(scratch);
   var current=new Version(Releases.VersionText);
   Check(Releases.Parse("{\"tag_name\":\"v0.3.0\"}")<current,"previous release");
   Check(Releases.Parse("{\"tag_name\":\"v0.4.0\"}")>current,"new release");
   Check(Releases.Parse("{\"tag_name\":\"0.3.1\"}")==current,"same release");
   Check(Lagoon.FitsDisplay(new System.Drawing.Size(1920,1080))&&
         Lagoon.FitsDisplay(new System.Drawing.Size(3440,1440))&&
         Lagoon.FitsDisplay(new System.Drawing.Size(3840,2160)),"display sizes");
   Check(!Lagoon.FitsDisplay(new System.Drawing.Size(3841,2160))&&
         !Lagoon.FitsDisplay(new System.Drawing.Size(3840,2161)),"buffer limits");
   try{Releases.Parse("{\"tag_name\":\"preview\"}");throw new Exception();}catch(FormatException){}
   if(args.Length>0){
    var v=Releases.Latest().GetAwaiter().GetResult();
    Console.WriteLine("GitHub response "+(v==null?"no public repo/release":v.ToString()));
   }
   return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}
 }
}
