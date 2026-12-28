using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Web.Script.Serialization;

// No entry or preferences are created until the user accepts in the UI.
sealed class Preferences {
 public int Theme=13,Radius=64,Gap=13,Blur=7,Tint=38,Bend=68,Curve=27;
 public bool Persian=true,Eco,Manual,Wallpaper;
 public string Photo;
 public bool Valid(){
  return (Worlds.Tile(Theme)>=0)&&Radius>=54&&Radius<=78&&
   Gap>=0&&Gap<=34&&Blur>=1&&Blur<=34&&Tint>=0&&Tint<=160&&Bend>=0&&Bend<=100&&Curve>=5&&Curve<=44;
 }
}
sealed class Startup {
 const string Signature="DeskAlive interactive wallpaper";
 readonly string exe,link,config;
 public Startup(string file,string startup,string data){
  exe=Path.GetFullPath(file);link=Path.Combine(startup,"DeskAlive.lnk");
  config=Path.Combine(data,"login.json");
 }
 public static Startup Current(){
  string folder=Environment.GetFolderPath(Environment.SpecialFolder.Startup);
  string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
  if(String.IsNullOrEmpty(folder)||String.IsNullOrEmpty(local))return null;
  return new Startup(Application.ExecutablePath,folder,Path.Combine(local,"DeskAlive"));
 }
 bool Shortcut(bool create){
  if(!create&&!File.Exists(link))return false;
  dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
  try{
   dynamic item=shell.CreateShortcut(link);
   try{
    if(create){
     if(File.Exists(link))throw new IOException();
     item.TargetPath=exe;item.Arguments="--login";item.Description=Signature;
     item.WorkingDirectory=Path.GetDirectoryName(exe);item.Save();return true;
    }
    return item.Description==Signature&&item.Arguments=="--login"&&String.Equals(item.TargetPath,exe,StringComparison.OrdinalIgnoreCase);
   }finally{Marshal.FinalReleaseComObject(item);}
  }finally{Marshal.FinalReleaseComObject(shell);}
 }
 public bool Enabled(){return Shortcut(false);}
 public void Enable(Preferences prefs){
  if(File.Exists(link)&&!Enabled())throw new IOException();
  Write(prefs);
  if(!Enabled())Shortcut(true);
  if(!Enabled())throw new IOException();
 }
 public void Disable(){
  if(!Enabled())throw new IOException();
  File.Delete(link);
  if(File.Exists(config))File.Delete(config);
 }
 public Preferences Read(){
  if(!Enabled()||!File.Exists(config)||new FileInfo(config).Length>65536)return null;
  var p=new JavaScriptSerializer().Deserialize<Preferences>(File.ReadAllText(config));
  if(p!=null)p.Theme=Worlds.Migrate(p.Theme);
  return p!=null&&p.Valid()?p:null;
 }
 public void Write(Preferences p){
  if(!p.Valid())throw new ArgumentException();
  Directory.CreateDirectory(Path.GetDirectoryName(config));
  string temp=config+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   File.WriteAllText(temp,new JavaScriptSerializer().Serialize(p));
   if(File.Exists(config))File.Replace(temp,config,null);else File.Move(temp,config);
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
}
sealed partial class Lagoon {
 Startup startup;
 bool login,restore,saveError;
 long saveAt;
 Preferences State(){
  return new Preferences{Theme=chosen,Radius=(int)radius,Gap=gap.Value,Blur=blur.Value,Tint=tint.Value,
   Bend=bend.Value,Curve=curve.Value,Photo=photo,Persian=fa,Manual=manual,Eco=low,Wallpaper=active};
 }
 void InitLogin(bool argument,string sandbox){
  try{
   startup=sandbox==null?Startup.Current():new Startup(Application.ExecutablePath,sandbox,sandbox);
   login=startup!=null&&startup.Enabled();
   if(!login)return;
   var p=startup.Read();if(p==null)return;
   chosen=p.Theme;current=Worlds.Tile(chosen);
   radius=padding.Value=p.Radius;gap.Value=p.Gap;blur.Value=p.Blur;tint.Value=p.Tint;bend.Value=p.Bend;curve.Value=p.Curve;
   photo=p.Photo;fa=p.Persian;manual=p.Manual;low=p.Eco;restore=argument&&p.Wallpaper;
  }catch{restore=false;saveError=true;}
 }
 void QueueSave(){if(login)saveAt=clock.ElapsedMilliseconds+450;}
 void SaveNow(){
  saveAt=0;if(!login)return;
  try{
   if(!startup.Enabled()){login=false;LoginText();return;}
   startup.Write(State());saveError=false;
  }catch{saveError=true;}
  LoginText();
 }
 void LoginText(){
  autostart.Text=login?T("روشن","On"):T("خاموش","Off");
  autostart.Selected=login;autostart.Invalidate();
  startupText.Text=saveError||profileError||worldError?T("خطا در ذخیرهٔ تنظیمات","Settings unavailable"):T("اجرا با ورود به ویندوز","Launch at sign-in");
  autostart.AccessibleName=startupText.Text+" "+autostart.Text;
 }
 void ToggleLogin(){
  if(!login){
   var message=T("با ورود شما به ویندوز، DeskAlive اجرا شود؟\nاگر والپیپر را فعال کرده باشی، همان تم برمی‌گردد. در غیر این صورت پیش‌نمایش باز می‌شود.\nمیان‌بر در پوشهٔ Startup حساب شما و تنظیمات، از جمله مسیر عکس انتخابی، روی همین رایانه ذخیره می‌شوند. برای لغو، همین گزینه را خاموش کن.",
    "Start DeskAlive when you sign in?\nAn activated wallpaper will resume. Otherwise the preview will open.\nThis adds a shortcut to your Startup folder and saves settings including your chosen photo path locally. Turn this off here to remove both.");
   if(MessageBox.Show(this,message,"DeskAlive",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
  }
  try{
   if(login)startup.Disable();else startup.Enable(State());
   login=!login;saveError=false;saveAt=0;
  }catch{
   MessageBox.Show(this,T("تغییر ممکن نشد. دسترسی پوشهٔ Startup و میان‌بر قبلی DeskAlive را بررسی کن.","Could not change startup. Check your Startup folder permissions and existing DeskAlive shortcut."),"DeskAlive");
  }
  LoginText();
 }
}
