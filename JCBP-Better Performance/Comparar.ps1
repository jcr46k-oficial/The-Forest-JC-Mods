param([Parameter(Mandatory=$true)][string]$Antes,[Parameter(Mandatory=$true)][string]$Despues)
$ErrorActionPreference='Stop'
$first=(Resolve-Path -LiteralPath $Antes).Path
$second=(Resolve-Path -LiteralPath $Despues).Path
if([IO.Path]::GetExtension($first) -eq '.csv'){
 function Read-Window([string]$file){
  $lines=@(Get-Content -LiteralPath $file)
  if($lines.Count -lt 2){throw 'CSV incompleto'}
  $lines[0..1] | ConvertFrom-Csv
 }
 $a=Read-Window $first
 $b=Read-Window $second
 foreach($col in 'width','height','quality','frames'){
  if(!$a.$col -or $a.$col -ne $b.$col){throw "Datos no comparables: $col"}
 }
 foreach($col in 'fps','mean_ms','p50_ms','p95_ms','p99_ms','max_ms','low1_fps','low01_fps','gc0','managed_end'){
  $x=[double]::Parse($a.$col,[Globalization.CultureInfo]::InvariantCulture)
  $y=[double]::Parse($b.$col,[Globalization.CultureInfo]::InvariantCulture)
  [pscustomobject]@{Metrica=$col;Antes=$x;Despues=$y;Diferencia=[math]::Round($y-$x,3)}
 }
 return
}
Add-Type -AssemblyName System.Drawing
if(!('JCImageCheck' -as [type])){
 Add-Type -ReferencedAssemblies 'System.Drawing' -TypeDefinition @"
using System;
using System.Drawing;
public static class JCImageCheck {
 public static string Compare(string path1,string path2){
  using(var a=new Bitmap(path1))using(var b=new Bitmap(path2)){
   if(a.Size!=b.Size)throw new Exception("Resoluciones diferentes");
   long total=0,diff=0;int peak=0;
   for(int y=0;y<a.Height;y++)for(int x=0;x<a.Width;x++){
    var p=a.GetPixel(x,y);var q=b.GetPixel(x,y);
    int r=p.R-q.R,g=p.G-q.G,z=p.B-q.B;
    int d=Math.Max(Math.Abs(r),Math.Max(Math.Abs(g),Math.Abs(z)));
    if(d>0)diff++;
    peak=Math.Max(peak,d);total+=r*r+g*g+z*z;
   }
   return String.Format("{0}x{1} | pixeles distintos {2} | max RGB {3}/255 | RMSE RGB {4:F5}",a.Width,a.Height,diff,peak,Math.Sqrt(total/(3.0*a.Width*a.Height)));
  }
 }
}
"@
}
[JCImageCheck]::Compare($first,$second)
