using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

partial class AGA {
 // The display lease expires even if the UI or telemetry stops updating.
 sealed class CursorIdle {
  Point previous;
  double due;
  bool active;
  public bool Hide(double now,bool eligible,Point position,bool input){
   if(!eligible){active=false;return false;}
   if(!active||position!=previous||input)due=now+1.5;
   previous=position;active=true;
   return now>=due;
  }
 }
 sealed class RaceCursor:IDisposable {
  [DllImport("Magnification.dll")] static extern bool MagInitialize();
  [DllImport("Magnification.dll")] static extern bool MagUninitialize();
  [DllImport("Magnification.dll")] static extern bool MagShowSystemCursor(bool visible);
  [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
  [DllImport("user32.dll")] static extern bool GetCursorPos(out Point p);
  [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint pid);
  readonly Stopwatch clock;
  readonly ManualResetEvent stop=new ManualResetEvent(false);
  readonly Thread thread;
  long expires;
  public volatile bool failed;
  public RaceCursor(Stopwatch watch){
   clock=watch;
   thread=new Thread(Run){Name="AGA cursor",IsBackground=true};
   thread.Start();
  }
  public void Permit(bool ok){Interlocked.Exchange(ref expires,ok?clock.ElapsedMilliseconds+140:0);}
  static bool Held(int key){return GetAsyncKeyState(key)<0;}
  static bool OverGame(IntPtr hwnd,Point pos){
   uint a,b;
   if(hwnd==IntPtr.Zero||GetWindowThreadProcessId(hwnd,out a)==0||GetWindowThreadProcessId(WindowFromPoint(pos),out b)==0)return false;
   return a==b;
  }
  void Run(){
   bool initialized=false,hidden=false;
   var idle=new CursorIdle();
   try{
    do{
     Point pos=Point.Empty;
     var game=GetForegroundWindow();
     bool active=clock.ElapsedMilliseconds<Interlocked.Read(ref expires)&&game==permittedWindow&&GetCursorPos(out pos)&&OverGame(game,pos);
     bool hide=idle.Hide(clock.Elapsed.TotalSeconds,active,pos,active&&(Held(1)||Held(2)||Held(4)||Held(27)||Held(9)));
     if(hide&&!hidden){
      if(!initialized)initialized=MagInitialize();
      if(!initialized){failed=true;return;}
      if(GetForegroundWindow()==game&&clock.ElapsedMilliseconds<Interlocked.Read(ref expires)){
       hidden=MagShowSystemCursor(false);
       if(!hidden){failed=true;return;}
      }
     }else if(!hide&&hidden){
      if(MagShowSystemCursor(true))hidden=false;
     }
    }while(!stop.WaitOne(15));
   }catch(Exception){failed=true;}
   finally{
    if(initialized){
     if(hidden)MagShowSystemCursor(true);
     MagUninitialize();
    }
   }
  }
  public IntPtr permittedWindow;
  public void Dispose(){
   Permit(false);stop.Set();if(thread.Join(500))stop.Dispose();
  }
 }
 partial class PanelForm {
  RaceCursor raceCursor;
  double checkGameAt;
  IntPtr gameWindow,lastForeground;
  bool cursorFailed;
  void CursorSetup(){
   FormClosing+=delegate{EndCursor();};
   Disposed+=delegate{EndCursor();};
  }
  void EndCursor(){if(raceCursor!=null){raceCursor.Dispose();raceCursor=null;}}
  void CursorTick(){try{UpdateCursor();}catch(Exception){EndCursor();cursorFailed=true;}}
  void UpdateCursor(){
   if(cursorFailed||pump==null)return;
   double now=watch.Elapsed.TotalSeconds;
   var reading=pump.latest;
   IntPtr current=GetForegroundWindow();
   bool live=scene==Page.Drive&&reading!=null&&reading.online&&reading.found&&now-reading.time<.1&&reading.age>=0&&reading.age<100&&current!=IntPtr.Zero;
   if(!live||current!=lastForeground||now>=checkGameAt){
    lastForeground=live?current:IntPtr.Zero;
    gameWindow=IntPtr.Zero;
    if(live){
     checkGameAt=now+.1;
     uint pid;
     GetWindowThreadProcessId(current,out pid);if(pid!=0){
      try{
       using(var game=Process.GetProcessById((int)pid)){
        if(game.ProcessName.Equals("AssettoCorsaEVO",StringComparison.OrdinalIgnoreCase)&&ReadCar()!="")gameWindow=current;
       }
      }catch(ArgumentException){}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
     }
    }
   }
   if(gameWindow==IntPtr.Zero){if(raceCursor!=null)raceCursor.Permit(false);return;}
   if(raceCursor==null)raceCursor=new RaceCursor(watch);
   if(raceCursor.failed){
    EndCursor();cursorFailed=true;
    return;
   }
   raceCursor.permittedWindow=gameWindow;raceCursor.Permit(true);
  }
 }
}
