using System;
using System.IO;
using System.Drawing;
using System.Text;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Diagnostics;
using System.Globalization;

// The receipt identifies retries of one weekly report. Never derive it from a device.
sealed class Usage : IDisposable {
 const string Endpoint="https://n8n.daastanam.ir/webhook/deskalive-v1-report";
 readonly string path;
 readonly Func<string,CancellationToken,Task<bool>> send;
 CancellationTokenSource pending;
 string week="",receipt="";
 bool first=true,delivered;
 DateTime retry;
 public bool Enabled{get;private set;}
 public Usage(string dir,Func<string,CancellationToken,Task<bool>> transport){
  send=transport??Post;
  if(String.IsNullOrEmpty(dir))return;
  path=Path.Combine(dir,"usage-v1.txt");
  try{
   var lines=File.ReadAllLines(path);
   Guid id;
   if(lines.Length!=5||lines[0]!="activated-v1"||!Guid.TryParseExact(lines[2],"N",out id)||id==Guid.Empty)return;
   week=lines[1];receipt=id.ToString("N");first=lines[3]=="first";delivered=lines[4]=="ok";Enabled=true;
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 static async Task<bool> Post(string payload,CancellationToken token){
  ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
  using(var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false})){
   client.Timeout=TimeSpan.FromSeconds(10);client.MaxResponseContentBufferSize=1024;
   using(var body=new StringContent(payload,Encoding.UTF8,"application/json"))
   using(var response=await client.PostAsync(Endpoint,body,token).ConfigureAwait(false)){
    if(response.StatusCode!=HttpStatusCode.OK)return false;
    return (await response.Content.ReadAsStringAsync().ConfigureAwait(false)).Trim()=="{\"accepted\":true}";
   }
  }
 }
 void Save(){
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  var tmp=path+".tmp";
  File.WriteAllLines(tmp,new[]{ "activated-v1",week,receipt,first?"first":"return",delivered?"ok":"pending" });
  if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
 }
 public void Activated(){
  if(Enabled||path==null)return;
  receipt=Guid.NewGuid().ToString("N");Enabled=true;
  try{Save();}catch(IOException){}catch(UnauthorizedAccessException){}
 }
 public async Task Report(DateTime utc,bool wallpaper){
  if(!wallpaper||!Enabled||pending!=null||utc<retry)return;
  var key=utc.Date.AddDays(-((int)utc.DayOfWeek+6)%7).ToString("yyyyMMdd",CultureInfo.InvariantCulture);
  if(week==key&&delivered)return;
  using(var call=new CancellationTokenSource()){
   pending=call;retry=utc.AddHours(1);
   try{
    if(week!=key){week=key;receipt=Guid.NewGuid().ToString("N");delivered=false;}
    Save(); // Durable before POST so a crash reuses the same receipt.
    string json="{\"receipt\":\""+receipt+"\",\"first\":"+(first?"true":"false")+"}";
    if(await send(json,call.Token)&&!call.IsCancellationRequested){
     delivered=true;first=false;retry=DateTime.MinValue;Save();
    }
   }catch(Exception e){Debug.WriteLine(e.GetType().Name);}
   finally{if(pending==call)pending=null;}
  }
 }
 public void Dispose(){if(pending!=null)pending.Cancel();}
}

sealed partial class Lagoon {
 Usage usage;
 readonly Chip privacy=new Chip(),autoPower=new Chip();
 readonly Label resources=new Label();
 long sampleAfter,usageAfter,priorCpu,priorTime,lastMotion;
 Point previousPointer;
 void UsageLabels(){
  privacy.Text=T("آمار هفتگی و حریم خصوصی","Weekly stats & privacy");
  autoPower.Text=T("خودکار","Auto");autoPower.Selected=!manual;autoPower.Invalidate();
 }
 void UsageInfo(){
  MessageBox.Show(this,T(
   "این گزارش کمک می‌کند استفادهٔ هفتگی از DeskAlive را تخمین بزنیم. پس از فعال‌سازی دستی، وقتی والپیپر دیده می‌شود، هر هفته دو مورد را خودکار می‌فرستیم.\n\n• یک کد تصادفی که هر هفته عوض می‌شود تا گزارش تکراری شمرده نشود.\n• اینکه این اولین گزارش موفق برنامه است یا نه.\n\nنام فایل‌ها، عکس‌ها، حرکت ماوس، شناسهٔ دستگاه و مصرف سیستم ارسال نمی‌شوند. سرور هنگام اتصال نشانی IP را می‌بیند. کدها پس از حدود سه هفته حذف می‌شوند. فقط جمع آمار در گیت‌هاب نمایش داده می‌شود.\n\nپیش‌نمایش به‌تنهایی گزارشی نمی‌فرستد. والپیپر آفلاین هم کار می‌کند.",
   "To estimate how many people use DeskAlive, we send a weekly report automatically after you activate a wallpaper, while it’s visible.\n\nThe report contains a random code that changes every week to avoid duplicate counts and a flag indicating whether this is the first report.\n\nWe don’t send filenames, images, mouse movements, device IDs or performance data. The server sees your IP address during the connection. Codes expire after about three weeks. Only totals appear on GitHub.\n\nPreview alone sends nothing. Wallpapers also work offline."),
   T("آمار هفتگی و حریم خصوصی","Weekly stats & privacy"),MessageBoxButtons.OK,MessageBoxIcon.Information,MessageBoxDefaultButton.Button1,fa?MessageBoxOptions.RtlReading|MessageBoxOptions.RightAlign:(MessageBoxOptions)0);
 }
 async void ReportUsage(){await usage.Report(DateTime.UtcNow,active&&!recover&&visible);}
}
