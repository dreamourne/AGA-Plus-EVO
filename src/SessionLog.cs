using System;
using System.IO;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Threading;
partial class AGA {
 static class SessionLog {
  static string last="",lastSpawn="",sampledSpawn="";
  public static string SpawnToken(string data){
   var matches=player.Matches(data);
   if(matches.Count==0)return "";
   Match m=matches[matches.Count-1];
   int line=data.LastIndexOf('\n',m.Index)+1;
   var date=Regex.Match(data.Substring(line,m.Index-line),@"^\[\d{4}-\d\d-\d\d \d\d:\d\d:\d\d\.\d+\]");
   return date.Success?date.Value+m.Groups[1].Value:"";
  }
  static volatile string completed;
  static volatile string sampledName;
  static int busy;
  static DateTime stamp;
  static string source="";
  static Regex player=new Regex(@"Creating player car controller for ([a-fA-F0-9]{16}-[a-fA-F0-9]{16})",RegexOptions.Compiled);
  public static string Extract(string data){
   MatchCollection matches=player.Matches(data);
   if(matches.Count==0)return "";
   if(data.LastIndexOf("onSetPlayerCurrentCarCommand: Set new car",StringComparison.Ordinal)>matches[matches.Count-1].Index)return "";
   string id=matches[matches.Count-1].Groups[1].Value;
   Match car=Regex.Match(data,@"Loaded car "+id+@" \(([A-Za-z0-9_-]{2,90})\)");
   if(!car.Success)car=Regex.Match(data,@"Car "+id+@" graphics load start - ([A-Za-z0-9_-]{2,90})");
   return car.Success?car.Groups[1].Value:"";
  }
  public static string Latest(bool test){
   string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),@"Saved Games\ACE\Logs");
   if(!Directory.Exists(folder))return "";
   FileInfo newest=null;
   foreach(var f in new DirectoryInfo(folder).GetFiles("log-*.txt"))if(newest==null||f.LastWriteTimeUtc>newest.LastWriteTimeUtc)newest=f;
   if(newest==null)return "";
   if(!test){
    bool current=false;
    foreach(var p in Process.GetProcessesByName("AssettoCorsaEVO"))using(p){if(newest.CreationTimeUtc>=p.StartTime.ToUniversalTime().AddSeconds(-1))current=true;}
    if(!current)return "";
    if(source==newest.FullName&&newest.LastWriteTimeUtc==stamp)return last;
   }
   using(var file=new FileStream(newest.FullName,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
    if(file.Length>8388608)file.Seek(-8388608,SeekOrigin.End);
    using(var r=new StreamReader(file)){
     string data=r.ReadToEnd(),result=Extract(data);if(!test){lastSpawn=result==""?"":SpawnToken(data);stamp=newest.LastWriteTimeUtc;source=newest.FullName;last=result;}return result;
    }
   }
  }
  // Consume a scan once. Never count a cached result as multiple confirmations.
  public static string Poll(string name,out string spawn){
   spawn="";
   if(Interlocked.Exchange(ref busy,1)!=0)return null;
   string result=completed;
   if(result!=null){
    if(sampledName!=name)result=null;
    else if(result!="")spawn=sampledSpawn;
    completed=null;
   }
   ThreadPool.QueueUserWorkItem(delegate{
     try{
      string id=Latest(false);
      sampledName=name;
      sampledSpawn=lastSpawn;completed=id;
     }catch(Exception){sampledName=name;completed="";}
     finally{Interlocked.Exchange(ref busy,0);}
   });
   return result;
  }
 }
}
