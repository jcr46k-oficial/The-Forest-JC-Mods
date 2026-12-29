param([string]$Antes="$PSScriptRoot\Antes.png",[string]$Despues="$PSScriptRoot\Despues.png")
$ErrorActionPreference='Stop'
if(!(Test-Path -LiteralPath $Antes -PathType Leaf) -or !(Test-Path -LiteralPath $Despues -PathType Leaf)){throw 'Coloca Antes.png y Despues.png junto a este script. Consulta PRUEBAS.md.'}
$cs=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$exe=Join-Path ([IO.Path]::GetTempPath()) ('JCBV-'+[guid]::NewGuid().ToString('N')+'.exe')
$out=Join-Path $PSScriptRoot ('Histograma-'+[DateTime]::Now.ToString('yyyyMMdd-HHmmss-fff')+'.csv')
try{
    & $cs /nologo /target:exe /platform:x64 /optimize+ /reference:System.Drawing.dll "/out:$exe" "$PSScriptRoot\Codigo\Histograma.cs"
    if($LASTEXITCODE){throw 'No se pudo compilar el analizador.'}
    & $exe $Antes $Despues $out
    if($LASTEXITCODE){throw 'No se pudo comparar el par.'}
    Write-Host "Histograma guardado en $out"
}finally{if([IO.File]::Exists($exe)){[IO.File]::Delete($exe)}}
