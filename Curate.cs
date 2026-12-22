// Maintainer-only utility. Never linked into the application or installer.
using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Drawing;
using System.Diagnostics;
class Curate {
 const string Key="DeskAlive-Catalog-v1";
 static int Main(string[] args){
  try{
   if(args.Length==1&&args[0]=="init"){
    if(File.Exists("community/public.txt")||CngKey.Exists(Key))throw new InvalidOperationException("Already initialized");
    var spec=new CngKeyCreationParameters{KeyUsage=CngKeyUsages.Signing,ExportPolicy=CngExportPolicies.None};
    spec.Parameters.Add(new CngProperty("Length",BitConverter.GetBytes(3072),CngPropertyOptions.None));
    using(var key=CngKey.Create(CngAlgorithm.Rsa,Key,spec))
    using(var rsa=new RSACng(key)){
     Directory.CreateDirectory("community");
     File.WriteAllText("community/public.txt",Convert.ToBase64String(rsa.ExportParameters(false).Modulus));
    }
    return 0;
   }
   bool approve=args.Length==3&&args[2]=="--approve-reviewed";
   if(args.Length<2||args.Length>3||args[0]!="inspect")return 2;
   var rows=File.ReadAllLines(args[1]);
   int revision=Int32.Parse(rows[0]);
   var lines=new List<string>{"DeskAlive/1 "+revision};
   if(rows.Length>65||rows.Length<2||revision<1)throw new InvalidDataException();
   for(int i=1;i<rows.Length;i++){
    string[] fields=rows[i].Split('|');
    if(fields.Length!=3||!Gallery.NameOK(fields[0])||!Gallery.NameOK(fields[1])||
       !System.Text.RegularExpressions.Regex.IsMatch(fields[2],@"\A[A-Za-z0-9_-]+\.deskalive\z"))throw new InvalidDataException();
    var p=WorldOptions.Import(Path.Combine(Path.GetDirectoryName(args[1]),fields[2]));
    lines.Add(fields[0]+"\t"+fields[1]+"\t"+new JavaScriptSerializer().Serialize(p));
    using(var proc=Process.GetCurrentProcess())
    using(var scene=new ShareScene(p,new Size(1920,1080),true)){
     var cpu=proc.TotalProcessorTime;
     for(int n=0;n<72;n++)using(var b=scene.Next(n)){
      if(n==36)b.Save("review-"+i+".png",System.Drawing.Imaging.ImageFormat.Png);
     }
     proc.Refresh();double ms=(proc.TotalProcessorTime-cpu).TotalMilliseconds/72;
     Console.WriteLine("{0} / {1}: {2:F1} CPU ms/frame, {3} MiB",fields[0],fields[1],ms,proc.WorkingSet64>>20);
     if(ms>80||proc.WorkingSet64>384L*1024*1024)throw new InvalidDataException("Resource review failed");
    }
   }
   if(!approve)return 0;
   var data=Encoding.UTF8.GetBytes(String.Join("\n",lines));
   using(var key=CngKey.Open(Key))using(var rsa=new RSACng(key)){
    byte[] sig=rsa.SignData(data,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
    byte[] packet=new byte[sig.Length+data.Length];
    sig.CopyTo(packet,0);data.CopyTo(packet,sig.Length);
    string pub=File.ReadAllText("community/public.txt"),file="community/approved.dag";
    int floor=File.Exists(file)?Gallery.Verify(File.ReadAllBytes(file),1,pub).Revision+1:1;
    Gallery.Verify(packet,floor,pub);
    File.WriteAllBytes(file,packet);
   }
   return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}
 }
}
