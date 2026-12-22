using System;
using System.Windows.Forms;
using System.Drawing;
using System.Threading;
using System.Runtime.InteropServices;
class PetTest {
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll",EntryPoint="GetWindowRect")] static extern bool NativeBounds(IntPtr h,out Box box);
 [StructLayout(LayoutKind.Sequential)]struct Box{public int l,t,r,b;}
 [STAThread]static int Main(){
  try{
   var screen=Screen.PrimaryScreen.WorkingArea;
   using(var test=new Form{Text="DeskAlive   /   Window edge test",StartPosition=FormStartPosition.Manual,Bounds=new Rectangle(screen.X+screen.Width/2,screen.Y+screen.Height/3,screen.Width/4,screen.Height/3)})
   using(var pet=new PetWindow()){
    test.Show();test.Activate();Application.DoEvents();Thread.Sleep(260);
    if(GetForegroundWindow()!=test.Handle)throw new Exception("Test window not foreground");
    Rectangle rect;Console.WriteLine("Test active="+(WindowEdges.Foreground(out rect)==test.Handle)+" "+rect+" Screen "+screen+" style "+Host.Style(test.Handle,-20).ToString("X"));
    int min=int.MaxValue,max=int.MinValue;
    for(int i=0;i<168;i++){
     if(i==41)test.Left+=20;
     pet.Advance(300+i*150);Application.DoEvents();
     if(!Host.IsWindowVisible(pet.Handle)||GetForegroundWindow()!=test.Handle)throw new Exception("Tick "+i+" Visible "+pet.Visible+" focus "+(GetForegroundWindow()==test.Handle)+" petActive "+(GetForegroundWindow()==pet.Handle)+" style "+Host.Style(pet.Handle,-20).ToString("X"));
     if((Host.Style(pet.Handle,-20)&0x08080020)!=0x08080020)throw new Exception("Layer styles");
     Box actual;
     if(!NativeBounds(pet.Handle,out actual))throw new Exception("Window bounds");
     if(Host.WindowFromPoint(new Point((actual.l+actual.r)/2,(actual.t+actual.b)/2))==pet.Handle)throw new Exception("Hit test");
     min=Math.Min(min,actual.b);max=Math.Max(max,actual.b);
     Thread.Sleep(12);
    }
    Console.WriteLine("Click-through and focus OK. Low/high {0}/{1}. Work area bottom {2}",max,min,screen.Bottom);
    if(max-min<screen.Height*.3)throw new Exception("No climb");
    test.WindowState=FormWindowState.Minimized;Application.DoEvents();pet.Advance(30000);
   }
   return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}
 }
}
