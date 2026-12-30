# Prueba aislada con los valores de fabrica y la base actualmente seleccionada.
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'Reglas.ps1')
$m=Join-Path (Split-Path -Parent $PSScriptRoot) 'TheForest_Data\Managed'
$game=Join-Path $m 'Assembly-CSharp.dll'
$hash=Get-BVHash $game
$base=Get-BVBase $hash
if(!$bvMap.ContainsKey($base)){throw 'Base no compatible.'}
if($base -ne $hash){$game=Join-Path $bvBackup "$base.bak"}
Confirm-BVHash $game $base
Confirm-BVHash $bvRuntime $bvSha
Confirm-BVHash $bvLink $bvToolSha
Confirm-BVHash "$bvFiles\Mono.Cecil.dll" 'C41BDB9FFD3C5F6E17D2382C1012D73703E035E3F1100245FDD4E08C8DC6EB5B'
$cs=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$folder=Join-Path ([IO.Path]::GetTempPath()) ('JCBV-'+[guid]::NewGuid().ToString('N'))
$mock=Join-Path $folder 'TheForest_Data\Managed'
$fx=Join-Path $folder 'JCBV-Better Visuals'
[void][IO.Directory]::CreateDirectory($mock)
[void][IO.Directory]::CreateDirectory($fx)
try{
    Copy-Item -LiteralPath "$bvFiles\Mono.Cecil.dll" -Destination $folder
    Copy-Item -LiteralPath $bvRuntime -Destination $mock
    & $bvLink $game $bvRuntime "$folder\BV.dll" $m
    if($LASTEXITCODE){throw 'No se pudo verificar la copia.'}
    Confirm-BVHash "$folder\BV.dll" $bvMap[$base]
    & $cs /nologo /target:exe /platform:x64 /optimize+ "/out:$folder\Verificar.exe" "/reference:$folder\Mono.Cecil.dll" "$bvRoot\Codigo\Verificar.cs"
    if($LASTEXITCODE){throw 'Error en Verificar.cs'}
    & $cs /nologo /target:library /optimize+ /codepage:65001 "/out:$folder\Pruebas.dll" "/reference:$mock\JCBV.dll" "/reference:$m\Assembly-CSharp.dll" "/reference:$m\UnityEngine.dll" "/reference:$m\TheForest.Modding.dll" "$bvRoot\Codigo\Pruebas.cs"
    if($LASTEXITCODE){throw 'Error en Pruebas.cs'}
    & $cs /nologo /target:exe /platform:x64 /optimize+ /codepage:65001 "/out:$folder\Sombras.exe" "$bvRoot\Codigo\PruebaSombras.cs" "$bvRoot\Codigo\Render.cs" "$bvRoot\Codigo\Mundo.cs"
    if($LASTEXITCODE){throw 'Compilacion de sombreado'}
    & "$folder\Sombras.exe"
    if($LASTEXITCODE){throw 'Simulacion de sombreado'}
    foreach($profile in 'Base','NaturalLite','NaturalEnhanced','Experimental','Vanilla'){
        [IO.File]::WriteAllText("$fx\JCBV.ini","Perfil=$profile`nMotor=2`nMundo=1`nQuitarDesenfoque=1`nQuitarBloom=1`nAlternarSombraLejana=1")
        & "$folder\Verificar.exe" $m $game "$folder\BV.dll" "$mock\JCBV.dll" "$folder\Pruebas.dll" $profile
        if($LASTEXITCODE){throw "Error en prueba $profile"}
    }
    Write-Host 'Pruebas .NET x64 superadas. No incluyen renderizado del juego.'
}finally{
    foreach($file in 'Sombras.exe','Verificar.exe','Pruebas.dll','BV.dll','Mono.Cecil.dll','TheForest_Data\Managed\JCBV.dll','JCBV-Better Visuals\JCBV.ini'){
        [IO.File]::Delete((Join-Path $folder $file))
    }
    foreach($path in $fx,$mock,(Split-Path -Parent $mock),$folder){[IO.Directory]::Delete($path,$false)}
}
