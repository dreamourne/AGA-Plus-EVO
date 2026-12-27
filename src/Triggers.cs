using System;
using System.Threading;
using Windows.Gaming.Input;

partial class AGA {
 // The grip motors still use the original mix. Trigger cues are independent of it.
 sealed class TriggerMix {
  double lt,rt,last=-1;
  public void Reset(){lt=rt=0;last=-1;}
  public void Frame(Feed f,Effects e,double t,double master,out double left,out double right){
   if(last<0||t-last>.1||t<last)Reset();
   double dt=last<0?.01:C(t-last,.001,.04);last=t;
   double brake=0,gas=0;
   if(f.brake>.04){
    double abs=f.abs?1:Math.Sqrt(U(f.absFx));
    double slip=U((f.brakeSlip-.05)/.21);
    double pulse=.55+.45*Math.Cos(2*Math.PI*11*t);
    brake=abs>.02?abs*pulse:f.locked?1:.8*Math.Sqrt(slip);
   }else if(f.gas>.06&&!f.abs&&!f.locked){
    double spin=Math.Sqrt(U((f.driveSlip-.08)/.42));
    gas=f.tcActive?.60+.40*Math.Cos(2*Math.PI*8*t):spin;
   }
   lt=f.brake>.04?lt+(brake-lt)*(1-Math.Exp(-dt/.013)):0;
   rt=f.brake<=.04&&f.gas>.06?rt+(gas-rt)*(1-Math.Exp(-dt/.017)):0;
   double gain=U(master)*U((f.speed-5)/12);
   left=U(lt*gain*e.lt);right=U(rt*gain*e.rt);
  }
 }

 // WGI does not expose an XInput slot. Do not guess when more than one pad is present.
 sealed class FourMotors:IDisposable {
  readonly Feedback grips=new Feedback();
  readonly Action<int,double,double> sendGrips;
  readonly Action<double,double,double,double> writeFour;
  public volatile int gripFrames,triggerFrames,triggerErrors;
  readonly object gate=new object();
  readonly Timer guard;
  Gamepad pad;
  int slot=-1;
  bool active,disposed;
  double nextScan;
  public volatile int status; // 0 unknown, 1 can request, 2 ambiguous, 3 unavailable
  public FourMotors(){sendGrips=grips.Send;writeFour=WritePad;guard=new Timer(delegate(object state){Stop();},null,-1,-1);}
  public FourMotors(Action<int,double,double> grip,Action<double,double,double,double> four):this(){
   sendGrips=grip;writeFour=four;status=1;slot=0;
  }
  void WritePad(double low,double high,double lt,double rt){
   var list=Gamepad.Gamepads;
   if(list.Count!=1||list[0]!=pad)throw new InvalidOperationException();
   pad.Vibration=new GamepadVibration{LeftMotor=U(low),RightMotor=U(high),LeftTrigger=U(lt),RightTrigger=U(rt)};
  }
  public static bool Unique(int count,int mask,int target){
   return count==1&&target>=0&&target<4&&mask==(1<<target);
  }
  public void Scan(int target,double now){
   lock(gate){
    if(disposed||target==slot&&now<nextScan)return;
    nextScan=now+1.5;
    if(slot!=target){Silence();slot=target;pad=null;}
    try{
     var list=Gamepad.Gamepads;
     int mask=0;
     for(int i=0;i<4;i++){State s;if(XInputGetState((uint)i,out s)==0)mask|=1<<i;}
     if(!Unique(list.Count,mask,target)){
      if(pad!=null)Silence();
      pad=null;status=list.Count>1||(mask&(mask-1))!=0?2:3;return;
     }
     var current=list[0];
     if(current!=pad){Silence();pad=current;}
     status=1;
    }catch(Exception){Silence();pad=null;status=3;}
   }
  }
  public bool Send(int target,double low,double high,double lt,double rt,bool useTriggers){
   lock(gate){
    if(disposed)return false;
    bool cue=useTriggers&&status==1&&target==slot&&Math.Max(lt,rt)>=.01;
    // Clear any previous extended report BEFORE restoring the current grip values.
    if(!cue&&active)StopExtended();
    // Always send the same grip values as RC1, even if Windows silently ignores WGI.
    sendGrips(target,low,high);
    if(Math.Max(low,high)>=.01)gripFrames++;
    if(!cue)return false;
    try{
     writeFour(low,high,lt,rt);
     active=true;triggerFrames++;guard.Change(200,-1);return true;
    }catch(Exception){
     triggerErrors++;StopExtended();pad=null;status=3;
     sendGrips(target,low,high);return false;
    }
   }
  }
  void StopExtended(){
   if(active&&pad!=null)try{pad.Vibration=new GamepadVibration();}catch(Exception){}
   active=false;guard.Change(-1,-1);
  }
  void Silence(){StopExtended();grips.Stop();}
  public void Stop(){lock(gate){if(!disposed)Silence();}}
  public void Dispose(){lock(gate){if(disposed)return;Silence();disposed=true;guard.Dispose();grips.Dispose();}}
 }
}
