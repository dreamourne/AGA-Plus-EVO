using System;
using System.IO;
using System.IO.Compression;
using System.Diagnostics;
using System.Linq;
partial class AGA {
 static void AssertRelease(bool ok,string label){if(!ok)throw new Exception(label);Console.WriteLine("PASS "+label);}
 static void RejectRelease(Action a,string label){
  try{a();}catch(InvalidDataException){AssertRelease(true,label);return;}
  throw new Exception(label);
 }
 public static void TestUpdates(string[] args){
  if(args.Length>0&&args[0]=="live"){
   var live=Updates.Latest();
   Console.WriteLine(Updates.Installed+" / GitHub "+live.tag_name);
   var a=Updates.Select(live,"0.0.1");
   var data=Updates.Download(a);
   Console.WriteLine("Verified portable archive. EXE bytes "+data.Length);
   return;
  }
  AssertRelease(!Updates.Newer("v1.4.0","1.4.0")&&Updates.Newer("v1.4.0","1.4.0-rc.1")&&Updates.Newer("v1.4.0","1.3.1-rc.1"),"1.4 upgrade path");
  string tag="v1.3.1",name="AGA-Plus-v1.3.1-Portable.zip";
  var asset=new Updates.Asset{name=name,browser_download_url="https://github.com/"+Updates.Repo+"/releases/download/"+tag+"/"+name};
  var r=new Updates.Release{draft=false,prerelease=false,tag_name=tag,assets=new[]{asset}};
  AssertRelease(!Updates.Newer("v1.3.0","1.3.1-rc.1")&&!Updates.Newer(tag,"1.3.1")&&!Updates.Newer("v1.4.0-beta.1","1.3.1")&&Updates.Newer("v1.10.0","1.9.2"),"stable numeric versions");
  r.prerelease=true;AssertRelease(Updates.Select(r,"1.3.0")==null,"skip prerelease");
  r.prerelease=false;r.draft=true;AssertRelease(Updates.Select(r,"1.3.0")==null,"skip draft");r.draft=false;
  byte[] archive,exe=File.ReadAllBytes(typeof(AGA).Assembly.Location);
  using(var b=new MemoryStream()){
   using(var z=new ZipArchive(b,ZipArchiveMode.Create,true)){
    using(var s=z.CreateEntry("AGA-Plus/AGAPlus.exe").Open())s.Write(exe,0,exe.Length);
    z.CreateEntry("AGA-Plus/Plus.ini");
   }
   archive=b.ToArray();
  }
  asset.size=archive.Length;
  RejectRelease(()=>Updates.Select(r,"1.3.0"),"reject missing digest");
  asset.digest="sha256:"+Updates.Hash(archive);
  AssertRelease(Updates.Select(r,"1.3.1-rc.1")==asset&&Updates.Extract(asset,archive).SequenceEqual(exe),"RC to stable, verified executable only");
  asset.browser_download_url="https://example.org/"+name;
  RejectRelease(()=>Updates.Select(r,"1.3.0"),"reject foreign asset");
  archive[50]^=1;
  RejectRelease(()=>Updates.Extract(asset,archive),"reject corrupted ZIP");
  RejectRelease(()=>Updates.StageFile(exe,tag,Updates.Hash(exe)),"reject mismatched version");
 }
}
class UpdateTests {
 static int Main(string[] args){try{AGA.TestUpdates(args);return 0;}catch(Exception e){Console.WriteLine(e);return 1;}}
}
