using System;
using System.Runtime.InteropServices;

// Endpoint meter only. There is no audio client, capture buffer or file.
sealed class AudioMeter:IDisposable {
 [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator{}
 [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IDevices {
  [PreserveSig]int Enumerate(int flow,uint mask,out IntPtr devices);
  [PreserveSig]int Default(int flow,int role,out IDevice device);
 }
 [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IDevice {
  [PreserveSig]int Activate(ref Guid id,uint context,IntPtr options,[MarshalAs(UnmanagedType.IUnknown)]out object result);
 }
 [ComImport,Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IPeak {[PreserveSig]int GetPeakValue(out float value);}
 IPeak meter;
 long refresh;
 int source;
 public bool Available{get{return meter!=null;}}
 public void Dispose(){
  if(meter!=null)Marshal.ReleaseComObject(meter);meter=null;source=0;refresh=0;
 }
 public float Read(int input,long now){
  if(input<1||input>2){Dispose();return 0;}
  if(source!=input||now>=refresh){
   Dispose();source=input;refresh=now+15000;
   IDevices devices=null;IDevice device=null;
   try{
    devices=(IDevices)new Enumerator();
    if(devices.Default(input-1,1,out device)<0||device==null)return 0;
    Guid id=typeof(IPeak).GUID;object value;
    if(device.Activate(ref id,23,IntPtr.Zero,out value)>=0)meter=value as IPeak;
   }catch(COMException){}catch(UnauthorizedAccessException){}
   finally{
    if(device!=null)Marshal.ReleaseComObject(device);
    if(devices!=null)Marshal.ReleaseComObject(devices);
   }
  }
  float sample=0;
  try{if(meter!=null&&meter.GetPeakValue(out sample)>=0)return Math.Max(0,Math.Min(1,sample));}
  catch(COMException){Dispose();}catch(UnauthorizedAccessException){Dispose();}
  return 0;
 }
}
