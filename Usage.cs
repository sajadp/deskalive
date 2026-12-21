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
  privacy.Text=T("دربارهٔ آمار هفتگی","Weekly stats info");
  autoPower.Text=T("خودکار","Auto");autoPower.Selected=!manual;autoPower.Invalidate();
 }
 void UsageInfo(){
  MessageBox.Show(this,T(
   "پس از اولین فعال‌سازی دستی، برنامه برای شمارش والپیپرهای فعال هر هفته یک کد تصادفی تازه و اینکه این اولین گزارش است یا نه به n8n.daastanam.ir می‌فرستد. گزارش خودکار است. پیش‌نمایش به‌تنهایی گزارشی نمی‌فرستد.\n\nهیچ نام فایل، شناسهٔ دستگاه یا آماری از مصرف سیستم ارسال نمی‌شود. سرور هنگام اتصال نشانی آی‌پی را می‌بیند. کدها پس از حدود سه هفته پاک می‌شوند و فقط آمار کلی در گیت‌هاب منتشر می‌شود. بدون اینترنت هم می‌توانی از والپیپر استفاده کنی.",
   "After the first manual activation, active wallpapers automatically report a fresh random weekly receipt and a first-report flag to n8n.daastanam.ir. Preview alone sends nothing.\n\nNo filenames, device ID or performance data are sent. The server sees your IP during the connection. Receipts expire after about three weeks. Only totals are public on GitHub. Wallpapers also work offline."),
   "DeskAlive",MessageBoxButtons.OK,MessageBoxIcon.Information);
 }
 async void ReportUsage(){await usage.Report(DateTime.UtcNow,active&&!recover&&visible);}
 void SampleResources(long now){
  if(!Visible||WindowState==FormWindowState.Minimized||now<sampleAfter)return;
  sampleAfter=now+2000;
  try{
   using(var p=Process.GetCurrentProcess()){
    long cpu=(long)p.TotalProcessorTime.TotalMilliseconds;
    string load=priorTime==0?"…":((cpu-priorCpu)*100.0/((now-priorTime)*Environment.ProcessorCount)).ToString("0.0")+"%";
    resources.Text="CPU  "+load+"     RAM  "+(p.WorkingSet64/1048576)+" MiB";
    priorCpu=cpu;priorTime=now;
   }
  }catch(System.ComponentModel.Win32Exception){resources.Text="";}
 }
}
