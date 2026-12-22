// Optional integration check. Only our transparent popup, kept outside the
// virtual desktop, is moved. No Explorer attachment or user input.
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using H=System.IntPtr;

static class EdgeProbe {
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern H CreateWindowEx(int ex,string cls,string title,int style,int x,int y,int w,int h,H parent,H menu,H instance,H param);
 [DllImport("user32.dll")]static extern bool DestroyWindow(H h);
 [DllImport("user32.dll")]static extern bool SetLayeredWindowAttributes(H h,int key,byte alpha,int flags);
 [DllImport("user32.dll")]static extern bool SetWindowPos(H h,H next,int x,int y,int w,int height,int flags);
 [STAThread] static int Main(){
  var loc=SystemInformation.VirtualScreen.Location;
  int x=loc.X-1600,y=loc.Y-1100;
  var handle=CreateWindowEx(0x80000,"STATIC","",unchecked((int)0x80000000),x+150,y+164,418,246,H.Zero,H.Zero,H.Zero,H.Zero);
  if(handle==H.Zero)return 1;
  try{
   if(!SetLayeredWindowAttributes(handle,0,0,2))return 2;
   using(var image=new Bitmap(950,620)){
    var scene=new Snow(image.Size,1);
    long k=handle.ToInt64();
    for(int i=0;i<2;i++){
     if(!SetWindowPos(handle,H.Zero,x+150+97*i,y+164+21*i,418,246,0x54))return 3;
     Rectangle box;
     if(!WindowEdges.VisibleFrame(handle,out box))return 4;
     box.Offset(-x,-y);
     Console.WriteLine("own off-screen HWND frame "+box);
     scene.Sync(new[]{new Lip(k,box.Left,box.Right,box.Top),new Lip(-1,0,950,610,true)});
     float depth=scene.Depth(k,box.Left+90);
     Console.WriteLine("depth="+depth+" grains="+scene.DustCount);
     if(i==0&&depth<=2||i==1&&(depth>2||scene.DustCount==0))return 5;
    }
    for(int i=0;i<12;i++){
     scene.Restore(image);
     scene.Render(image,Point.Empty,.042f,false,70,true);
     long owner;
     var r=scene.Spill(out owner);
     if(!r.IsEmpty&&owner==k){
      Console.WriteLine("spilled on own frame "+r);return 0;
     }
    }
    return 6;
   }
  }finally{DestroyWindow(handle);}
 }
}
