using System;
using System.Net;
using System.Net.Http;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
static class Releases {
 public const string VersionText="0.8.1";
 public const string Repo="sajadp/deskalive",Author="https://sajadparvaneh.ir/";
 public const string Site="https://github.com/"+Repo+"/releases/latest";
 public const string Api="https://api.github.com/repos/"+Repo+"/releases/latest";
 public class Asset{public string name{get;set;}public string browser_download_url{get;set;}}
 public class Entry{public string tag_name{get;set;}public bool prerelease{get;set;}public bool draft{get;set;}public Asset[] assets{get;set;}}
 public class Result{public Version Version;public string Download;}
 public static Version Parse(string json){return Read(json).Version;}
 public static Result Read(string json){
  var e=new JavaScriptSerializer().Deserialize<Entry>(json);
  Version v;
  if(e==null||e.draft||e.prerelease||String.IsNullOrEmpty(e.tag_name)||!Version.TryParse(e.tag_name.TrimStart('v','V'),out v)||v.Build<0||v.Revision>=0)throw new FormatException();
  var result=new Result{Version=v};
  var name="DeskAlive-"+v+"-win-x64.zip";
  var url="https://github.com/"+Repo+"/releases/download/v"+v+"/"+name;
  if(e.tag_name=="v"+v&&e.assets!=null)foreach(var a in e.assets)
   if(a!=null&&a.name==name&&a.browser_download_url==url)result.Download=url;
  return result;
 }
 public static async Task<Result> Latest(){
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  using(var client=new HttpClient()){
   client.Timeout=TimeSpan.FromSeconds(8);client.MaxResponseContentBufferSize=1024*1024;
   client.DefaultRequestHeaders.UserAgent.ParseAdd("DeskAlive/"+VersionText);
   using(var answer=await client.GetAsync(Api).ConfigureAwait(false)){
    if(answer.StatusCode==HttpStatusCode.NotFound)return null;
    answer.EnsureSuccessStatusCode();
    return Read(await answer.Content.ReadAsStringAsync().ConfigureAwait(false));
   }
  }
 }
}
sealed partial class Lagoon {
 int checkState;
 Releases.Result latest;
 static readonly Version currentVersion=new Version(Releases.VersionText);
 void Visit(string url){
  try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}
  catch{MessageBox.Show(this,url,"DeskAlive");}
 }
 async void CheckRelease(){
  if(checkState==1)return;
  if(checkState==4){Visit(latest.Download??Releases.Site);return;}
  if(checkState==5||checkState==3){Visit(Releases.Site);checkState=0;UpdateText();return;}
  checkState=1;UpdateText();
  try{
   latest=await Releases.Latest();
   checkState=latest==null?3:latest.Version>currentVersion?4:2;
  }catch{checkState=5;}
  if(!IsDisposed&&!Disposing)UpdateText();
 }
 void UpdateText(){
  checkBtn.Enabled=checkState!=1;
  checkBtn.Text=checkState==4&&latest.Download!=null?T("دانلود نسخه","Download ZIP"):
   checkState>=3?T("دیدن در گیت‌هاب","Open GitHub"):T("بررسی نسخه","Check updates");
  releaseInfo.Text=checkState==0?T("بررسی دستی از گیت‌هاب","Manual check via GitHub"):
   checkState==1?T("در حال بررسی…","Checking…"):
   checkState==2?T("نسخهٔ جدیدتری پیدا نشد","No newer stable version"):
   checkState==3?T("مخزن یا نسخهٔ عمومی پیدا نشد","No public repo or release found"):
   checkState==4?T("نسخهٔ جدید  ","New release  ")+latest.Version:T("بررسی ممکن نشد. از مرورگر امتحان کن.","Check failed. Try in your browser.");
 }
}
