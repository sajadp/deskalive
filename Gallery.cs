using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Net.Http;
using System.Threading.Tasks;
using System.Collections.Generic;

sealed class Gallery {
 public sealed class Entry {
  public string Title,Author;
  public WorldPreset Look;
  public override string ToString(){return Title+"   /   "+Author;}
 }
 public int Revision;
 public readonly List<Entry> Items=new List<Entry>();
 public const string Feed="https://raw.githubusercontent.com/sajadp/deskalive/main/community/approved.dag";
 public const int Limit=131072;
 public static bool NameOK(string s){
  return s!=null&&s.Trim().Length>0&&Regex.IsMatch(s,@"\A[\p{L}\p{M}\p{Nd} ._\-\u200c]{1,42}\z");
 }
 internal static byte[] Resource(string name){
  using(var stream=typeof(Gallery).Assembly.GetManifestResourceStream(name))
  using(var reader=new BinaryReader(stream))return reader.ReadBytes(Limit+1);
 }
 public static Gallery Read(byte[] packet,int floor){
  return Verify(packet,floor,Encoding.UTF8.GetString(Resource("gallery-key")));
 }
 // Authenticate exact bytes before decoding any metadata or presets.
 internal static Gallery Verify(byte[] packet,int floor,string key){
  if(packet.Length>Limit||packet.Length<385)throw new InvalidDataException();
  var sig=new byte[384];Buffer.BlockCopy(packet,0,sig,0,sig.Length);
  var body=new byte[packet.Length-sig.Length];Buffer.BlockCopy(packet,sig.Length,body,0,body.Length);
  using(var rsa=new RSACng()){
   rsa.ImportParameters(new RSAParameters{Modulus=Convert.FromBase64String(key),Exponent=new byte[]{1,0,1}});
   if(!rsa.VerifyData(body,sig,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1))throw new InvalidDataException();
  }
  var rows=new UTF8Encoding(false,true).GetString(body).Split('\n');
  var result=new Gallery();
  if(rows.Length<2||rows.Length>65||!rows[0].StartsWith("DeskAlive/1 ",StringComparison.Ordinal)
    ||!Int32.TryParse(rows[0].Substring(12),out result.Revision)||result.Revision<Math.Max(1,floor))throw new InvalidDataException();
  for(int i=1;i<rows.Length;i++){
   var row=rows[i].Split('\t');
   if(row.Length!=3||!NameOK(row[0])||!NameOK(row[1]))throw new InvalidDataException();
   result.Items.Add(new Entry{Title=row[0],Author=row[1],Look=WorldOptions.Parse(row[2])});
  }
  return result;
 }
 public static Gallery Offline(string file){
  var builtIn=Read(Resource("gallery"),1);
  try{if(File.Exists(file)&&new FileInfo(file).Length<=Limit)return Read(File.ReadAllBytes(file),builtIn.Revision);}
  catch(Exception){}
  return builtIn;
 }
 public static async Task<Gallery> Refresh(string file,int floor,HttpMessageHandler transport=null){
  using(var http=new HttpClient(transport??new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false})){
   http.Timeout=TimeSpan.FromSeconds(15);http.MaxResponseContentBufferSize=Limit;
   var data=await http.GetByteArrayAsync(Feed).ConfigureAwait(false);
   var gallery=Read(data,floor);
   if(gallery.Revision==floor)return Offline(file);
   Directory.CreateDirectory(Path.GetDirectoryName(file));
   string tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
   try{
    File.WriteAllBytes(tmp,data);
    if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
   return gallery;
  }
 }
}
