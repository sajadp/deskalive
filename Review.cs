using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

// Maintainer utility. Read data only from a saved issue snippet, never run it.
// Approval is tied to the exact normalized candidate from the preview step.
class Review {
 static string Fingerprint(Design item){
  using(var sha=SHA256.Create())
   return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(item)))).Replace("-","");
 }
 static int Main(string[] args){
  if(args.Length!=1&&args.Length!=3){Console.Error.WriteLine("Review.exe candidate.json [--approve FINGERPRINT]");return 1;}
  try{
   var items=Design.Read(args[0]);
   if(items.Count!=1)throw new InvalidDataException("Expected a single candidate");
   var item=items[0];var look=item.Look();
   string id=Fingerprint(item);
   using(var proc=Process.GetCurrentProcess())
   using(var view=new Scene(new Size(1920,1080),1,item.Theme,item.Radius)){
    view.Configure(look,SkyState.At(DateTime.Now,look));
    var points=new List<Point>();
    for(int i=0;i<24;i++)points.Add(new Point(74+90*(i/8),88+109*(i%8)));
    view.Set(points,true);
    for(int i=0;i<12;i++)view.Tick(new Point(640,400),.042f);
    var start=proc.TotalProcessorTime;
    for(int i=0;i<144;i++){
     view.AudioLevel=item.Theme==25?(i%20)/20f:0;
     view.Tick(new Point(350+i*9,500+(int)(220*Math.Cos(i*.07))),1f/24);
    }
    proc.Refresh();
    double ms=(proc.TotalProcessorTime-start).TotalMilliseconds/144;
    long memory=proc.PeakWorkingSet64/1048576;
    Console.WriteLine("{0}  CPU {1:0.00} ms/frame  peak {2} MiB",item,ms,memory);
    if(ms>30||memory>220)throw new InvalidDataException("Resource budget exceeded");
    if(args.Length==1){
     view.Frame.Save("review-preview.png");
     Console.WriteLine("Check preview, text, rights and author before approval. Fingerprint "+id);return 0;
    }
   }
   if(args[1]!="--approve"||args[2]!=id)throw new InvalidDataException("Review this exact candidate first");
   string file=Path.GetFullPath("gallery-v1.json");
   if(!File.Exists(file))throw new FileNotFoundException(file);
   var catalog=Design.Read(file);
   if(catalog.Exists(x=>x.Title==item.Title&&x.Author==item.Author))throw new InvalidDataException("Already listed");
   catalog.Add(item);Design.Write(file,catalog);
   Console.WriteLine("Approved locally. Review the diff before merging.");return 0;
  }catch(Exception ex){Console.Error.WriteLine("Rejected: "+ex.Message);return 2;}
 }
}
