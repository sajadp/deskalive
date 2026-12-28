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
   int reports=0;
   string sent=null;
   Func<string,System.Threading.CancellationToken,System.Threading.Tasks.Task<bool>> mock=delegate(string json,System.Threading.CancellationToken token){
    sent=json;reports++;return System.Threading.Tasks.Task.FromResult(reports!=1);
   };
   var utc=new DateTime(2026,12,20,20,0,0,DateTimeKind.Utc);
   using(var u=new Usage(scratch,mock)){
    u.Report(utc,true).Wait();
    Check(reports==0&&!u.Enabled&&Directory.GetFiles(scratch).Length==0,"no report on unattended upgrade");
    u.Activated();Check(u.Enabled,"automatic on activation");
    u.Report(utc,false).Wait();Check(reports==0,"no report from preview");
    u.Report(utc,true).Wait();u.Report(utc.AddMinutes(25),true).Wait();
    Check(reports==1&&sent.EndsWith("\"first\":true}"),"failed delivery cooldown");
   }
   using(var u=new Usage(scratch,mock)){
    string first=sent;u.Report(utc.AddHours(1),true).Wait();
    Check(reports==2&&sent==first,"same receipt on retry after restart");
    u.Report(utc.AddHours(2),true).Wait();Check(reports==2,"no duplicate");
    u.Report(utc.AddHours(4),true).Wait();
    Check(reports==3&&sent.Substring(0,44)!=first.Substring(0,44)&&sent.EndsWith("\"first\":false}"),"new receipt Monday UTC");
    u.Report(utc.AddDays(10),false).Wait();Check(reports==3,"no report when inactive");
   }
   File.Delete(Path.Combine(scratch,"usage-v1.txt"));
   Directory.Delete(scratch);
   var current=new Version(Releases.VersionText);
   Check(Releases.Parse("{\"tag_name\":\"v0.9.1\"}")<current,"previous release");
   Check(Releases.Parse("{\"tag_name\":\"v0.9.4\"}")>current,"new release");
   Check(Releases.Parse("{\"tag_name\":\"0.9.3\"}")==current,"same release");
   string asset="DeskAlive-0.9.3-win-x64.zip",url="https://github.com/sajadp/deskalive/releases/download/v0.9.3/"+asset;
   string jsonAsset="{\"tag_name\":\"v0.9.3\",\"assets\":[{\"name\":\""+asset+"\",\"browser_download_url\":\""+url+"\"}]}";
   Check(Releases.Read(jsonAsset).Download==url&&Releases.Read(jsonAsset.Replace("github.com","example.org")).Download==null,"exact ZIP or release fallback");
   var msi=Releases.Read(jsonAsset.Replace(".zip",".msi"));
   Check(msi.Package(true)==url.Replace(".zip",".msi")&&msi.Package(false)==null&&Releases.Read(jsonAsset).Package(true)==null,"no ZIP substitution for installed users");
   Check(Releases.Read(jsonAsset.Replace(".zip",".msi").Replace("github.com","example.org")).Installer==null,"reject untrusted installer");
   Check(Releases.Offered(current,current,new Version(0,9,2))&&!Releases.Offered(current,current,null)&&
    !Releases.Offered(current,new Version(0,9,1),current),"compare installed product separately from ZIP");
   try{Releases.Read("{\"tag_name\":\"v0.9.3\",\"prerelease\":true}");throw new Exception();}catch(FormatException){}
   Check(Lagoon.FitsDisplay(new System.Drawing.Size(1920,1080))&&
         Lagoon.FitsDisplay(new System.Drawing.Size(3440,1440))&&
         Lagoon.FitsDisplay(new System.Drawing.Size(3840,2160)),"display sizes");
   Check(Lagoon.FitsDisplay(new System.Drawing.Size(2160,3840))&&
         Lagoon.FitsDisplay(new System.Drawing.Size(7680,4320))&&
         !Lagoon.FitsDisplay(new System.Drawing.Size(8192,8192))&&
         !Lagoon.FitsDisplay(new System.Drawing.Size(0,2161)),"portrait and bounded high resolution");
   try{Releases.Parse("{\"tag_name\":\"preview\"}");throw new Exception();}catch(FormatException){}
   if(args.Length>0){
    var v=Releases.Latest().GetAwaiter().GetResult();
    Console.WriteLine("GitHub response "+(v==null?"no public repo/release":v.Version+" "+v.Download));
   }
   return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}
 }
}
