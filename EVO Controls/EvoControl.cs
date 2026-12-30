// SimDeck EVO -- on-demand SimHub ShellMacros. No hooks, polling service or network.
// Each invocation handles just one user tap, only in the foreground game.
using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading;
using System.Text.RegularExpressions;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

static class EvoControl {
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int l,t,r,b; }
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out int id);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr hwnd,out Rect rect);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr hwnd,ref Point pt);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out Point pos);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x,int y);
    [DllImport("user32.dll")] static extern void mouse_event(uint flags,uint x,uint y,uint data,UIntPtr extra);
    [DllImport("user32.dll")] static extern void keybd_event(byte key,byte scan,uint flags,UIntPtr extra);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point pt);
    static IntPtr game;
    static Point origin;
    static MemoryMappedViewAccessor telemetry;
    static OcrEngine ocr;
    static readonly string logFile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SimDeckEvoLastAction.txt");
    static void Status(string message) {
        try { File.WriteAllText(logFile,DateTime.Now.ToString("s")+"  "+message); } catch {}
    }
    static bool Active() {
        Rect r; Point p=new Point();
        return game!=IntPtr.Zero && GetForegroundWindow()==game && GetClientRect(game,out r)
            && r.r==3440 && r.b==1440 && ClientToScreen(game,ref p) && p==origin;
    }
    static bool Paused(){return Active() && telemetry.ReadInt32(4)==3;}
    static bool Free() {
        foreach (int k in new int[]{1,2,16,17,18,27,91,92}) if(GetAsyncKeyState(k)<0) return false;
        return true;
    }
    static Bitmap Area(int x,int y,int w,int h) {
        if(!Paused()) throw new InvalidOperationException("Not on a paused EVO screen");
        Bitmap b=new Bitmap(w,h,PixelFormat.Format32bppArgb);
        using (Graphics g=Graphics.FromImage(b)) g.CopyFromScreen(origin.X+x,origin.Y+y,0,0,b.Size);
        return b;
    }
    // Only small menu-label rectangles are recognized locally. No image files are created.
    static string Letters(Bitmap b,int threshold) {
        int w=b.Width*2,h=b.Height*2;
        byte[] raw=new byte[w*h*4];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++) {
            Color c=b.GetPixel(x/2,y/2);
            byte v=(byte)(Math.Min(c.R,Math.Min(c.G,c.B))>=threshold?0:255);
            int p=(y*w+x)*4; raw[p]=raw[p+1]=raw[p+2]=v;raw[p+3]=255;
        }
        if(ocr==null)ocr=OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language("en-US"))??OcrEngine.TryCreateFromUserProfileLanguages();
        using(var writer=new Windows.Storage.Streams.DataWriter()){
        writer.WriteBytes(raw);
        using(var img=SoftwareBitmap.CreateCopyFromBuffer(writer.DetachBuffer(),BitmapPixelFormat.Bgra8,w,h,BitmapAlphaMode.Ignore)){
            var op=ocr.RecognizeAsync(img);
            for(int j=0;j<200 && op.Status==Windows.Foundation.AsyncStatus.Started;j++)Thread.Sleep(10);
            string text=op.GetResults().Text;
            return Regex.Replace(text.ToUpperInvariant(),"[^A-Z]","");
        }
    }}
    static bool Label(int cy,string expected) {
        using(Bitmap b=Area(1515,cy-22,410,44)){
            return Letters(b,165)==expected || Letters(b,215)==expected;
        }
    }
    static bool Button(int x,int y,int dx) {
        Point before;
        if(!Paused()||!Free()||!GetCursorPos(out before))return false;
        int sx=origin.X+x,sy=origin.Y+y;
        if(WindowFromPoint(new Point(sx,sy))!=game || !SetCursorPos(sx,sy))return false;
        try {
            Thread.Sleep(80);
            Point check;
            if(!Paused()||!Free()||!GetCursorPos(out check)||check.X!=sx||check.Y!=sy||WindowFromPoint(check)!=game)return false;
            mouse_event(2,0,0,0,UIntPtr.Zero);
            try {
                Thread.Sleep(75);
                if(dx!=0 && Paused()) { SetCursorPos(sx+dx,sy); Thread.Sleep(85); }
            } finally {mouse_event(4,0,0,0,UIntPtr.Zero);}
            return true;
        } finally {
            Point end;
            if(Active()&&GetCursorPos(out end)&&Math.Abs(end.X-sx)<12&&Math.Abs(end.Y-sy)<4)SetCursorPos(before.X,before.Y);
        }
    }
    static bool White(Color c){return Math.Min(c.R,Math.Min(c.B,c.G))>241;}
    // The 3440 x 1440 camera page has a 426 px rail, range 10..90 degrees.
    static int Thumb(Bitmap rail) {
        int start=-1,best=-1;
        for(int x=0;x<rail.Width;x++){
            bool solid=White(rail.GetPixel(x,12)) && White(rail.GetPixel(x,7)) && White(rail.GetPixel(x,17));
            if(solid && start<0)start=x;
            if(!solid && start>=0){
                if(x-start>=14 && x-start<=23){
                    if(best!=-1)return -1;
                    best=(start+x-1)/2;
                }
                start=-1;
            }
        }
        if(best<13||best>443)return -1;
        return 1620+best;
    }
    static int Slider(){
        using(Bitmap b=Area(1160,442,100,43)){
            if(Letters(b,209)!="FOV" && Letters(b,235)!="FOV")return -1;
        }
        using(Bitmap rail=Area(1620,452,456,25))return Thumb(rail);
    }
    static int Degrees(int x){return 10+(int)Math.Round((x-1635)*80.0/426);}
    static string Run(string action){
        if(!Active()||!Free())return "Use the 3440x1440 EVO window with no modifier or mouse button held.";
        bool pits=action=="SimDeckEvoPits";
        int direction=action=="SimDeckEvoFovUp"?1:-1;
        if(!pits && action!="SimDeckEvoFovUp" && action!="SimDeckEvoFovDown")return "Unknown command";
        if(telemetry.ReadInt32(4)==2){
            if(telemetry.ReadInt16(58)!=0)return "Stop the car or pause first";
            if(!Active()||!Free())return "Focus changed";
            keybd_event(27,1,0,UIntPtr.Zero);
            try{Thread.Sleep(90);}finally{keybd_event(27,1,2,UIntPtr.Zero);}
            for(int j=0;j<20&&!Paused();j++)Thread.Sleep(60);
            Thread.Sleep(430);
        }
        if(!Paused())return "Open the EVO pause menu";
        if(pits){
            if(!Label(694,"BACKTOPITLANE")|| !Label(606,"VIEWSETTINGS"))return "Back to Pitlane not found. Open the pause menu.";
            return Button(1720,694,0)?"Selected Back to Pitlane. Confirm in EVO if prompted.":"Menu lost focus";
        }
        if(Label(606,"VIEWSETTINGS") && Label(535,"SETTINGS")){
            if(!Button(1720,606,0))return "Menu lost focus";
            Thread.Sleep(550);
        }
        int x=Slider();
        if(x<0)return "Select View Settings > Camera. FOV slider not recognized.";
        if((x<=1636 && direction<0)||(x>=2060 && direction>0))return "FOV limit";
        if(!Button(x,464,direction*6))return "No adjustment. Focus changed.";
        Thread.Sleep(160);
        int after=Slider();
        if(after<0)return "Check FOV on Camera page";
        if((after-x)*direction<2)return "Slider unchanged";
        return "FOV "+Degrees(x)+" -> "+Degrees(after)+". Select Apply in EVO to save.";
    }

    static int SelfTest(){
        foreach(string s in new[]{"FOV","BACK TO PITLANE","VIEW SETTINGS","SETTINGS","RESTART SESSION"}){
            using(var b=new Bitmap(400,44)){
                using(var g=Graphics.FromImage(b))using(var font=new Font("Arial",20,FontStyle.Bold,GraphicsUnit.Pixel)){
                    g.Clear(Color.FromArgb(30,30,30));g.DrawString(s,font,Brushes.White,10,8);
                }
                string found=Letters(b,165);Console.WriteLine("{0} => {1}",s,found);
                if(found!=s.Replace(" ",""))return 1;
            }
        }
        using(var b=new Bitmap(456,25))using(var g=Graphics.FromImage(b)){
            for(int deg=10;deg<=90;deg++){
                g.Clear(Color.Black);
                int x=15+(int)Math.Round(426.0*(deg-10)/80);
                g.FillRectangle(Brushes.LightGray,15,4,x-15,16);
                g.FillEllipse(Brushes.White,x-11,1,22,22);
                if(Degrees(Thumb(b))!=deg)return 2;
            }
            g.Clear(Color.White); if(Thumb(b)!=-1)return 3;
        }
        Console.WriteLine("Passed 81 slider positions and blank-screen rejection");return 0;
    }
    [MTAThread]
    static int Main(string[] args){
        if(args.Length==1 && args[0]=="--test")return SelfTest();
        SetProcessDPIAware();
        using(var guard=new Mutex(false,@"Local\SimDeckEvoControls")){
            if(!guard.WaitOne(0))return 0;
            try{
                game=GetForegroundWindow(); int pid;
                GetWindowThreadProcessId(game,out pid);
                using(var p=Process.GetProcessById(pid))if(p.ProcessName!="AssettoCorsaEVO")return 0;
                if(!ClientToScreen(game,ref origin))return 0;
                using(var file=MemoryMappedFile.OpenExisting(@"Local\acevo_pmf_graphics",MemoryMappedFileRights.Read))
                using(telemetry=file.CreateViewAccessor(0,72,MemoryMappedFileAccess.Read)){
                    string cmd=Path.GetFileNameWithoutExtension(System.Reflection.Assembly.GetExecutingAssembly().Location);
                    Status(cmd+" - "+Run(cmd));
                }
            }catch(Exception e){Status(e.GetType().Name+" - "+e.Message);}
            finally {guard.ReleaseMutex();}
        }
        return 0;
    }
}
