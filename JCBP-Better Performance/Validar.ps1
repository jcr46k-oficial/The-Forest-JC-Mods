# Ejecutar desde el paquete instalado. Aislar el simulador de las DLL de Unity.
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$jc=Join-Path $root 'JCMods'
$managed=Join-Path $root 'TheForest_Data\Managed'
$game=Join-Path $managed 'Assembly-CSharp.dll'
$original=Join-Path $jc 'Respaldo\Original.dll.bak'
$compiler=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
function Confirm-Input($file,$expected){
 if((Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ne $expected){throw "Archivo no compatible: $file"}
}
# If JCBV is linked, exercise the exact pre-visual assembly verified by its installer.
$bare='2EF1CA3222971165F9036953E1B0C2924D472ED26C15D519BD408CE662AFB4F3'
if((Get-FileHash -LiteralPath $game -Algorithm SHA256).Hash -eq '0192621667E4D7F615112E2E166E4DC1CC521E370C09C0E05D606BB8BFDD9EE5'){
    $game=Join-Path $root "JCBV-Better Visuals\Respaldo\$bare.bak"
    Write-Host 'JCBV activo. Se prueba la base verificada de JCBP. Usa Validar.cmd de JCBV para probar tambien el enlace visual.'
}
Confirm-Input $game $bare
Confirm-Input $original '3FCB3958D5C6A04C16B010A056BC0798EC4E1A4705CDC1E974D70BA2FB5C1C59'
Confirm-Input "$jc\Codigo\Mono.Cecil.dll" 'C41BDB9FFD3C5F6E17D2382C1012D73703E035E3F1100245FDD4E08C8DC6EB5B'
Confirm-Input "$managed\JCForest.dll" ([IO.File]::ReadAllText("$jc\Respaldo\JCForest.sha256").Trim())
$work=Join-Path ([IO.Path]::GetTempPath()) ('JCBP-test-'+[Guid]::NewGuid().ToString('N'))
[void](New-Item -ItemType Directory -Path $work)
try{
 $lib=Join-Path $work 'Mono.Cecil.dll'
 Copy-Item -LiteralPath "$jc\Codigo\Mono.Cecil.dll" -Destination $lib
 $files=@("$jc\Codigo\JC.cs","$PSScriptRoot\Codigo\IrisXe.cs","$PSScriptRoot\Codigo\JCBP.cs","$PSScriptRoot\Codigo\RenderMod.cs","$root\JCQOL-Quality of Life\Codigo\JCQOL.cs","$root\JCMIC-More item Cap\Codigo\JCMIC.cs")
 & $compiler /nologo /platform:x64 /optimize+ /main:JC "/reference:$lib" "/out:$work\Base.exe" $files
 if($LASTEXITCODE){throw 'Compilacion base'}
 & "$work\Base.exe" $original $work $managed 151
 if($LASTEXITCODE){throw 'Perfil base'}
 foreach($name in 'InterfazOriginal','Inventario','Suite','Auditoria'){
  $tests=@("$jc\Pruebas\$name.cs")
  if($name -eq 'Suite'){$tests+=("$jc\Pruebas\Proyecciones.cs")}
  & $compiler /nologo /platform:x64 /optimize+ "/reference:$lib" "/out:$work\$name.exe" $tests
  if($LASTEXITCODE){throw "Compilacion $name"}
 }
 & "$work\InterfazOriginal.exe" $original $game "$managed\JCForest.dll"
 if($LASTEXITCODE){throw 'Interfaz'}
 $factor=5
 foreach($line in [IO.File]::ReadAllLines("$jc\Opciones.ini")){if($line -match '^JCMIC=([1235])$'){$factor=[int]$Matches[1]}}
 & "$work\Inventario.exe" $game $managed $factor
 if($LASTEXITCODE){throw 'Inventario'}
 & "$work\Suite.exe" $managed "$work\Render.dll" $game "$managed\JCForest.dll"
 if($LASTEXITCODE){throw 'Simulacion'}
 & "$work\Auditoria.exe" $original $game
 if($LASTEXITCODE){throw 'Auditoria'}
}finally{
 foreach($leaf in 'Base.exe','Mono.Cecil.dll','151.dll','Iris.dll','Render.dll','Suite.exe','Auditoria.exe','InterfazOriginal.exe','Inventario.exe'){
  $file=Join-Path $work $leaf
  if([IO.File]::Exists($file)){[IO.File]::Delete($file)}
 }
 [IO.Directory]::Delete($work,$false)
}
