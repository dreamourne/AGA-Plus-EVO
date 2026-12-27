using System;
using System.IO;
using System.Windows.Forms;
using System.Threading;

partial class AGA {
 public static int Cycle(string[] args){
  if(args[0]=="apply-release"||args[0]=="restart-release")return Updates.Apply(args);
  if(args[0]=="rollback"){
   Updates.DetectRollback();
   return File.Exists(root+"Updates.off")?0:3;
  }
  var bytes=File.ReadAllBytes(args[0]);
  string tag=args[2],name="AGA-Plus-"+tag+"-Portable.zip";
  var asset=new Updates.Asset{name=name,digest="sha256:"+args[1],size=bytes.Length,
   browser_download_url="https://github.com/"+Updates.Repo+"/releases/download/"+tag+"/"+name};
  var release=new Updates.Release{tag_name=tag,draft=false,prerelease=false,assets=new[]{asset}};
  using(var gate=Updates.LockFolder(2000)){
   if(gate==null||Updates.Select(release,Updates.Installed)==null)return 4;
   var app=Updates.Extract(asset,bytes);string hash=Updates.Hash(app);
   Updates.StageFile(app,tag,hash);
   if(args[3]=="damage")File.AppendAllText(root+Updates.Stage,"damage");
   Updates.Launch(tag,hash,true);
   Thread.Sleep(500);
   if(File.Exists(root+"AGAPlus.previous.exe"))return 5;
  }
  return 0;
 }
}
class CycleTest {
 static int Main(string[] args){try{return AGA.Cycle(args);}catch(Exception e){Console.WriteLine(e);return 1;}}
}
