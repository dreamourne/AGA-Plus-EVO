using System;
partial class AGA {
 public static void TestUpdates(string[] args){
  var r=new Updates.Release{tag_name="v1.4.2",draft=false,prerelease=false};
  if(Updates.Available(r,"1.4.1")!="v1.4.2"||Updates.Available(r,"1.4.2")!=null||Updates.Available(r,"1.5.0")!=null)throw new Exception("versions");
  if(Updates.PageUrl!="https://github.com/dreamourne/AGA-Plus-EVO/releases/latest")throw new Exception("URL");
  r.draft=true;if(Updates.Available(r,"1.4.1")!=null)throw new Exception("draft");
  r.draft=false;r.prerelease=true;if(Updates.Available(r,"1.4.1")!=null)throw new Exception("preview");
  r.prerelease=null;if(Updates.Available(r,"1.4.1")!=null)throw new Exception("incomplete");
  r.prerelease=false;
  foreach(string tag in new[]{null,"v1.4.2-beta","v1.4.2/evil","https://example.org","v1.4.2\n"}){
   r.tag_name=tag;if(Updates.Available(r,"1.4.1")!=null)throw new Exception("tag");
  }
  Console.WriteLine("PASS notification version, channel and fixed URL");
  if(args.Length>0&&args[0]=="live")Console.WriteLine("GitHub latest: "+Updates.Latest().tag_name);
 }
}
class UpdateTests { static void Main(string[] args){AGA.TestUpdates(args);} }
