using System;
using System.Diagnostics;
using System.Windows.Forms;
using Windows.Gaming.Input;
partial class AGA {
 // XInput does not expose a stable identity. A Windows display name is a hint only.
 sealed class PadInventory {
  public int mask,neutralMask;
  public string name="",tools="";
  public bool hiddenDriver;
  public double time;
  public string Slots {
   get{string s="";for(int i=0;i<4;i++)if((mask&(1<<i))!=0)s+=(s.Length==0?"":", ")+i;return s==""?"—":s;}
  }
  public static int Only(int mask){
   for(int i=0;i<4;i++)if(mask==(1<<i))return i;
   return -1;
  }
  public static PadInventory Scan(){
   var a=new PadInventory();
   for(int i=0;i<4;i++){State s;if(XInputGetState((uint)i,out s)==0){a.mask|=1<<i;if(PadRecovery.Neutral(s))a.neutralMask|=1<<i;}}
   try{a.ReadName();}catch(Exception){}
   if(Only(a.mask)<0){
    foreach(string n in new[]{"DS4Windows","reWASD","reWASDEngine","DSX","InputMapper","steam"}){
     try{var ps=Process.GetProcessesByName(n);
      if(ps.Length!=0)a.tools+=(a.tools==""?"":", ")+n;
      foreach(var p in ps)p.Dispose();
     }catch(Exception){}
    }
    try{using(var key=Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\HidHide"))a.hiddenDriver=key!=null;}catch(Exception){}
   }
   return a;
  }
  void ReadName(){
   var pads=Gamepad.Gamepads;
   if(pads.Count!=1||Only(mask)<0)return;
   var raw=RawGameController.FromGameController(pads[0]);
   if(raw!=null)name=(raw.DisplayName??"").Replace("\r"," ").Replace("\n"," ").Trim();
  }
  public string Hint(Reading r){
   if(r!=null&&!r.found&&r.slot>=0&&mask!=0)
    return T("Slot lost. Select the correct XInput slot in Diagnostics while parked.","Слот потерян. На стоянке выберите нужный XInput в диагностике.");
   if(mask!=0&&Only(mask)<0)return T("Multiple inputs. Select one slot. Check for duplicate mappings.","Несколько входов. Выберите слот и проверьте дубли эмуляторов.");
   if(mask==0&&hiddenDriver)return T("HidHide installed. Check whether AGA Plus can see the controller.","Установлен HidHide. Проверьте доступ AGA Plus к геймпаду.");
   if(mask==0&&tools!="")return T("Check mapping or Steam Input. Try one controller over USB.","Проверьте эмуляцию или Steam Input. Подключите один геймпад по USB.");
   if(mask==0)return T("Check joy.cpl. Try USB. PS4/5 needs one XInput mapper.","Проверьте joy.cpl и USB. Для PS4/5 нужен один эмулятор XInput.");
   return T("Move the left stick to check the selected slot.","Отклоните левый стик для проверки слота.");
  }
 }
 sealed class PadRecovery {
  int temporary=-1,otherPads,previous=-1,candidate=-1;
  double since;
  public int Port(int selected){return selected>=0?selected:temporary;}
  public void Reset(){temporary=previous=candidate=-1;otherPads=0;}
  public void Observe(int selected,Reading r,PadInventory scan,double t,bool safe){
   if(selected>=0){Reset();return;}
   if(r==null||r.slot<0||t-r.time>.15||t-scan.time>3){candidate=-1;return;}
   if(r.found){
    if(previous!=r.slot){previous=r.slot;otherPads=0;}
    otherPads|=scan.mask&~(1<<r.slot);candidate=-1;return;
   }
   if(!safe||r.online||r.slot!=previous){candidate=-1;return;}
   int next=PadInventory.Only(scan.mask);
   if(next<0||next==previous||(otherPads&scan.mask)!=0){candidate=-1;return;}
   if(next!=candidate){candidate=next;since=t;return;}
   if(t-since<1.5||scan.time<=since)return;
   if(scan.neutralMask!=scan.mask){candidate=-1;return;}
   temporary=next;previous=next;candidate=-1;otherPads=0;
  }
  public static bool Neutral(State s){return Math.Abs((int)s.x)<1966&&Math.Abs((int)s.y)<2949&&s.lt<=3&&s.rt<=3&&s.buttons==0;}
 }
 partial class PanelForm {
  readonly PadRecovery recoveryPad=new PadRecovery();
  volatile PadInventory inventory=new PadInventory();
  int scanning;
  double scanAt;
  int SessionPad(){return recoveryPad.Port(pad);}
  void DetectPads(){
   double t=watch.Elapsed.TotalSeconds;
   var r=pump==null?null:pump.latest;
   if(r==null)return;
   if(t>=scanAt&&System.Threading.Interlocked.CompareExchange(ref scanning,1,0)==0){
    scanAt=t+(r.found?2:r.slot>=0||setup!=null&&setup.Visible||diagnostics!=null&&diagnostics.Visible?1:5);
    System.Threading.ThreadPool.QueueUserWorkItem(delegate{
     try{var a=PadInventory.Scan();a.time=watch.Elapsed.TotalSeconds;inventory=a;}
     catch(Exception){}finally{System.Threading.Interlocked.Exchange(ref scanning,0);}
    });
   }
   bool safe=scene!=Page.Drive&&scene!=Page.Loading&&scene!=Page.Pause&&!sweep.Busy&&!calibration.armed&&t-bind>=9;
   recoveryPad.Observe(pad,r,inventory,t,safe);
  }
 }
}
