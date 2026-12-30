# Crea una compilacion de desarrollo aislada sin tocar Bin ni Managed.
$ErrorActionPreference='Stop'
$k=$PSScriptRoot
$m=Join-Path (Split-Path -Parent $k) 'TheForest_Data\Managed'
$cs=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$out=Join-Path $k ('Compilacion-'+[guid]::NewGuid().ToString('N').Substring(0,8))
[void][IO.Directory]::CreateDirectory($out)
Copy-Item -LiteralPath "$k\Bin\Mono.Cecil.dll","$k\Bin\Mono.Cecil.LICENSE.txt" -Destination $out
$refs=foreach($n in 'mscorlib','System','System.Core','UnityEngine','UnityEngine.UI','Assembly-CSharp','Assembly-CSharp-firstpass','bolt','bolt.user','TheForest.Commons','TheForest.Modding','Rewired_Core') {"/reference:$m\$n.dll"}
$src=foreach($n in 'Luz','Ajustes','Registro','DebugPanel','FrameWindow','Render','Calidad','Proyeccion','Mundo'){"$k\Codigo\$n.cs"}
& $cs /nologo /noconfig /nostdlib /codepage:65001 /target:library /optimize+ "/out:$out\JCBV.dll" $refs $src
if($LASTEXITCODE){throw 'Error al compilar la biblioteca.'}
& $cs /nologo /platform:x64 /optimize+ /codepage:65001 /target:exe "/reference:$out\Mono.Cecil.dll" "/out:$out\EnlazarVisual.exe" "$k\Codigo\Enlace.cs"
if($LASTEXITCODE){throw 'Error enlace'}
Write-Host "Compilacion separada en $out"
