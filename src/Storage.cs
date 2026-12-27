using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
partial class AGA {
 static string recovery="";
 static bool OwnWatcher(object command){
  return string.Equals(command as string,"\""+Application.ExecutablePath+"\" watch",StringComparison.OrdinalIgnoreCase);
 }
 static void AtomicText(string path,string data){
  string temp=path+".tmp-"+Guid.NewGuid().ToString("N");
  File.WriteAllText(temp,data);
  if(File.Exists(path))File.Replace(temp,path,path+".bak");else File.Move(temp,path);
 }
 static void Atomic(string path,IEnumerable<string> lines){AtomicText(path,string.Join(Environment.NewLine,lines)+Environment.NewLine);}
 static bool Number(string value){
  double n;return double.TryParse(value,NumberStyles.Float,CultureInfo.InvariantCulture,out n)&&!double.IsNaN(n)&&!double.IsInfinity(n);
 }
 static bool IsConfig(string file,string[] lines){
  if(file=="Hints.ini"||file=="Theme.ini")return lines.Length==1&&(file=="Hints.ini"?(lines[0]=="EN"||lines[0]=="RU"):(lines[0]=="Teal"||lines[0]=="Motorsport"));
  if(file=="Vibration.ini"||file=="Triggers.ini"){
   int n;return lines.Length==(file=="Triggers.ini"?2:6)&&lines.All(x=>int.TryParse(x,out n)&&n>=0&&n<=100);
  }
  if(file=="Plus.ini"){
   if(lines.Length<7||lines.Length>9)return false;
   for(int i=0;i<lines.Length;i++){
    if(i==4||i==5){int value;if(!int.TryParse(lines[i],out value)||value<(i==4?0:45)||value>100)return false;}
    else if(lines[i]!="True"&&lines[i]!="False")return false;
   }
   return true;
  }
  string[] names=file=="AngleHold.ini"?Slide.keys:
   "Rate RateIncrease TargetSlip Counter DynamicLimit Response MaxSelfDeg Damping DeadZone SlipDeg LockDeg Wheelbase SideSign YawSign Pad VJoy".Split(' ');
  var seen=new HashSet<string>();
  foreach(var line in lines){
   if(line.Trim()==""||line.StartsWith("#"))continue;
   string[] kv=line.Split('=');
   if(kv.Length!=2||!names.Contains(kv[0])||!seen.Add(kv[0])||!Number(kv[1]))return false;
   if(file=="AngleHold.ini"||kv[0]=="Pad"||kv[0]=="VJoy"){
    int n;if(!int.TryParse(kv[1],out n))return false;
    if(kv[0]=="Pad"?n< -1||n>3:kv[0]=="VJoy"?n<1||n>16:n<0||n>100)return false;
   }
  }
  return seen.Count>=(file=="AngleHold.ini"?3:12)&&names.Take(file=="AngleHold.ini"?3:12).All(k=>seen.Contains(k));
 }
 static readonly Dictionary<string,string> Defaults=new Dictionary<string,string>{
   {"AGA.ini","Rate=0.4 RateIncrease=0.1 TargetSlip=1 Counter=0.5 DynamicLimit=0.4 Response=0.35 MaxSelfDeg=90 Damping=0.5 DeadZone=0.08 SlipDeg=7 LockDeg=32 Wheelbase=2.6 SideSign=1 YawSign=1 Pad=-1 VJoy=1"},
   {"Triggers.ini","80 60"},
   {"Vibration.ini","100 100 100 40 0 30"},
   {"Plus.ini","True True True True 100 100 False False True"},
   {"AngleHold.ini","AngleHold=100 TransitionSpeed=50 SpinProtection=40"},
   {"Theme.ini","Teal"},{"Hints.ini","EN"}};
 static void ResetPreferences(){
  string backup=root+"Backup-"+Guid.NewGuid().ToString("N");
  Directory.CreateDirectory(backup);
  foreach(string file in Defaults.Keys)File.Copy(root+file,Path.Combine(backup,file));
  try{foreach(var kv in Defaults)Atomic(root+kv.Key,kv.Value.Split(' '));}
  catch{foreach(string file in Defaults.Keys)File.Copy(Path.Combine(backup,file),root+file,true);throw;}
 }
 static void ValidateSettings(){
  recovery="";
  foreach(var kv in Defaults){
   string path=Path.Combine(root,kv.Key);
   if(File.Exists(path)&&IsConfig(kv.Key,File.ReadAllLines(path)))continue;
   string[] restore=kv.Value.Split(' ');
   bool backup=File.Exists(path+".bak")&&IsConfig(kv.Key,File.ReadAllLines(path+".bak"));
   if(backup)restore=File.ReadAllLines(path+".bak");
   bool damaged=File.Exists(path);
   if(damaged)File.Move(path,path+".invalid-"+Guid.NewGuid().ToString("N"));
   Atomic(path,restore);
   if(damaged||backup)recovery+=kv.Key+(backup?" (backup) ":" (defaults) ");
  }
 }
}
