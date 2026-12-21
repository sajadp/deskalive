using System;
using System.Net;
using System.Net.Http;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
static class Releases {
 public const string VersionText="0.3.1";
 public const string Repo="sajadp/deskalive",Author="https://sajadparvaneh.ir/";
 public const string Site="https://github.com/"+Repo+"/releases/latest";
 public const string Api="https://api.github.com/repos/"+Repo+"/releases/latest";
 public class Entry{public string tag_name{get;set;}}
 public static Version Parse(string json){
  var e=new JavaScriptSerializer().Deserialize<Entry>(json);
  Version v;
  if(e==null||String.IsNullOrEmpty(e.tag_name)||!Version.TryParse(e.tag_name.TrimStart('v','V'),out v)||v.Build<0)throw new FormatException();
  return new Version(v.Major,v.Minor,v.Build);
 }
 public static async Task<Version> Latest(){
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  using(var client=new HttpClient()){
   client.Timeout=TimeSpan.FromSeconds(8);client.MaxResponseContentBufferSize=1024*1024;
   client.DefaultRequestHeaders.UserAgent.ParseAdd("DeskAlive/"+VersionText);
   using(var answer=await client.GetAsync(Api).ConfigureAwait(false)){
    if(answer.StatusCode==HttpStatusCode.NotFound)return null;
    answer.EnsureSuccessStatusCode();
    return Parse(await answer.Content.ReadAsStringAsync().ConfigureAwait(false));
   }
  }
 }
}
sealed partial class Lagoon {
 int checkState;
 Version latest;
 static readonly Version currentVersion=new Version(Releases.VersionText);
 void Visit(string url){
  try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}
  catch{MessageBox.Show(this,url,"DeskAlive");}
 }
 async void CheckRelease(){
  if(checkState==1)return;
  if(checkState==4){Visit(Releases.Site);return;}
  checkState=1;UpdateText();
  try{
   latest=await Releases.Latest();
   checkState=latest==null?3:latest>currentVersion?4:2;
  }catch{checkState=5;}
  if(!IsDisposed&&!Disposing)UpdateText();
 }
 void UpdateText(){
  checkBtn.Enabled=checkState!=1;
  checkBtn.Text=checkState==4?T("دیدن نسخه","View release"):T("بررسی نسخه","Check updates");
  releaseInfo.Text=checkState==0?T("بررسی دستی از گیت‌هاب","Manual check via GitHub"):
   checkState==1?T("در حال بررسی…","Checking…"):
   checkState==2?T("نسخهٔ جدیدتری پیدا نشد","No newer stable version"):
   checkState==3?T("مخزن یا نسخهٔ عمومی پیدا نشد","No public repo or release found"):
   checkState==4?T("نسخهٔ جدید  ","New release  ")+latest:T("بررسی ممکن نشد. دوباره تلاش کن.","Check failed. Please retry.");
 }
}
