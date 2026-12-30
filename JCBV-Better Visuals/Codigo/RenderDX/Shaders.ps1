$ErrorActionPreference='Stop'
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class Bytecode {
 [DllImport("d3dcompiler_47.dll",CharSet=CharSet.Ansi)] static extern int D3DCompile(byte[] data,UIntPtr size,string name,IntPtr macros,IntPtr include,string entry,string target,uint flags,uint unused,out IntPtr code,out IntPtr error);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate IntPtr Get(IntPtr blob);
 static IntPtr Read(IntPtr b,int i){return ((Get)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(b),i*IntPtr.Size),typeof(Get)))(b);}
 public static byte[] Build(string s,string entry){
 byte[] bytes=System.Text.Encoding.ASCII.GetBytes(s); IntPtr b,e;
 int hr=D3DCompile(bytes,(UIntPtr)bytes.Length,"imagen",IntPtr.Zero,IntPtr.Zero,entry,"cs_5_0",32768,0,out b,out e);
 if(hr<0)throw new Exception(e==IntPtr.Zero?hr.ToString():Marshal.PtrToStringAnsi(Read(e,3)));
 byte[] result=new byte[(int)Read(b,4)];Marshal.Copy(Read(b,3),result,0,result.Length);Marshal.Release(b);if(e!=IntPtr.Zero)Marshal.Release(e);return result;
 }
}
'@
$s=[IO.File]::ReadAllText("$PSScriptRoot\imagen.hlsl")
foreach($h in 'ffx_a.h','ffx_fsr1.h'){$s=$s.Replace(('#include "'+$h+'"'),[IO.File]::ReadAllText("$PSScriptRoot\$h"))}
$o=foreach($k in 'easu','rcas','flow','mid','realFrame'){
 $bytes=[Bytecode]::Build($s,$k)
 Write-Host "$k $($bytes.Length)"
 'static const unsigned char '+$k+'Code[]={'+($bytes -join ',')+'};'
}
[IO.File]::WriteAllLines("$PSScriptRoot\shaders.h",[string[]]$o)
