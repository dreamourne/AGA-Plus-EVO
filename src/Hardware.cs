using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using System.IO;

partial class AGA {
 const string DriverPage="https://github.com/BrunnerInnovation/vJoy/releases";
 [DllImport(dll,CallingConvention=CallingConvention.Cdecl)]
 [return: MarshalAs(UnmanagedType.I1)]
 static extern bool DriverMatch(out ushort library,out ushort driver);
 static class Hardware {
  static readonly object gate=new object();
  static bool loaded,matched;
  public static string versions="";
  public static volatile string slots="";

  public static IEnumerable<string> Locations(){
   // Use machine installations only. Never search downloads or the current directory.
   foreach(var view in new[]{RegistryView.Registry64,RegistryView.Registry32}){
    using(var hive=RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,view))
    using(var list=hive.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall")){
     if(list==null)continue;
     foreach(string sub in list.GetSubKeyNames()){
      string folder=null;
      try{
       using(var key=list.OpenSubKey(sub)){
        if(key!=null&&Convert.ToString(key.GetValue("DisplayName")).StartsWith("vJoy",StringComparison.OrdinalIgnoreCase))
         folder=key.GetValue("InstallLocation") as string;
       }
      }catch(UnauthorizedAccessException){}catch(System.Security.SecurityException){}catch(IOException){}
      if(!String.IsNullOrWhiteSpace(folder)&&folder.Length>2&&folder[1]==':'&&folder[2]=='\\')
       yield return Path.Combine(folder,@"x64\vJoyInterface.dll");
     }
    }
   }
  }
  public static string Locate(){
   try{foreach(var path in Locations())if(File.Exists(path))return path;}catch(Exception){}
   return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"vJoy\x64\vJoyInterface.dll");
  }
  public static string Driver(){
   lock(gate){
    try{
     if(!loaded){
      var path=Locate();
      if(!File.Exists(path))return "Missing vJoy x64 DLL";
      if(LoadLibrary(path)==IntPtr.Zero)return "Cannot load vJoy x64 DLL";
      loaded=true;
     }
     if(!vJoyEnabled())return "Driver disabled";
     if(!matched){
      ushort lib,drv;
      matched=DriverMatch(out lib,out drv);
      versions=String.Format("DLL {0:X} / driver {1:X}",lib,drv);
      if(!matched)return "Driver mismatch";
     }
     return null;
    }catch(EntryPointNotFoundException){return "Incompatible vJoy API";}
    catch(DllNotFoundException){return "Missing vJoy x64 DLL";}
    catch(BadImageFormatException){return "Cannot load vJoy x64 DLL";}
   }
  }
  public static string FindAxes(Func<uint,string> check){
   var ready=new List<string>();
   for(uint i=1;i<=16;i++)if(check(i)==null)ready.Add(i.ToString());
   return String.Join(", ",ready);
  }
  public static string Scan(){
   try{
    string error=Driver();
    slots=error==null?FindAxes(Devices.CheckDevice):"";
    return error;
   }catch(Exception){slots="";return "Incompatible vJoy API";}
  }
  public static string Advice(string error){
   if(error==null||error=="Connected")return "Bind vJoy X to steering in EVO.";
   if(error.StartsWith("Busy"))return "Close the other feeder or select a free ID.";
   switch(error){
    case "X axis missing":case "Device not configured":return "Enable a device and X in Configure vJoy.";
    case "Driver disabled":return "Check Enable vJoy at the bottom left of Configure vJoy.";
    case "Driver mismatch":case "Incompatible vJoy API":return "Repair vJoy x64 and restart Windows.";
    case "Missing vJoy x64 DLL":case "Cannot load vJoy x64 DLL":return "Install vJoy x64 and restart AGA Plus.";
    default:return "Check the device in Configure vJoy. Retry.";
   }
  }
 }
}
