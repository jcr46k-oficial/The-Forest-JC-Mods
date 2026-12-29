# JCBV 1.1.1. Solo bases conocidas de The Forest x64 y JC Mods 2.5.
$bvRoot=$PSScriptRoot
$bvBackup=Join-Path $bvRoot 'Respaldo'
$bvFiles=Join-Path $bvRoot 'Bin'
$bvRuntime=Join-Path $bvFiles 'JCBV.dll'
$bvLink=Join-Path $bvFiles 'EnlazarVisual.exe'
$bvMap=@{
'3FCB3958D5C6A04C16B010A056BC0798EC4E1A4705CDC1E974D70BA2FB5C1C59'='ED12CFC74A0333875F149B6F69DC8A0B2B9024797563083F07A628E99F24E21D'
'A24E2F862432540E12BC8E6DD4113F5627FFFC665BA2A19BB865266823691BA7'='4C15434489702AE5DBD976401A65CC365ACB8B06D70ED223907596768ED405C6'
'2EF1CA3222971165F9036953E1B0C2924D472ED26C15D519BD408CE662AFB4F3'='C7DFCA23A6EEB8860237695618A6036F83861A65EAAD77A8197ACEC291185097'
}
$bvSha='58F5466F3612E4ECE06A0216B720B765546AB23C9A7C8C9EB8E49A665CB37B57'
$bvToolSha='FC8AB53A0D28B512CC2143EE103E85379D11C2CC75619CDD1AC8425A44139479'
$bvManagerSha='DD438E561F4650233A1F418750BE18B1BE520B349536C0D1CE2CBD18DAFC749D'
function Get-BVHash([string]$file){
    $item=Get-Item -LiteralPath $file -Force
    if($item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw "Archivo no valido $file"}
    return (Get-FileHash -Algorithm SHA256 -LiteralPath $file).Hash
}
function Confirm-BVHash([string]$file,[string]$sha){
    if((Get-BVHash $file) -ne $sha){throw "Firma distinta en $file. Se conserva el archivo."}
}
function Confirm-BVFolder([string]$name){
    $entry=Get-Item -LiteralPath $name -Force
    if(!$entry.PSIsContainer -or ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw "Carpeta no valida $name"}
}
function Confirm-BVClosed {
    if(Get-Process -Name TheForest,TheForest32,TheForestVR,TheForestServer -ErrorAction SilentlyContinue){throw 'Cierra The Forest antes de aplicar cambios.'}
}
function Get-BVBase([string]$sha){
    foreach($key in $bvMap.Keys){if($bvMap[$key] -eq $sha){return $key}}
    return $sha
}
function Save-BVBackup([string]$file,[string]$name,[string]$sha){
    Confirm-BVFolder $bvBackup
    $dest=Join-Path $bvBackup $name
    Confirm-BVHash $file $sha
    if(![IO.File]::Exists($dest)){[IO.File]::Copy($file,$dest,$false)}
    Confirm-BVHash $dest $sha
}
function New-BVAssembly([string]$file,[string]$sha,[string]$stage,[string]$folder){
    if(!$bvMap.ContainsKey($sha)){throw 'Base incompatible con JCBV 1.1.1.'}
    Confirm-BVFolder $bvFiles
    Confirm-BVHash $bvLink $bvToolSha
    Confirm-BVHash $bvRuntime $bvSha
    Confirm-BVHash (Join-Path $bvFiles 'Mono.Cecil.dll') 'C41BDB9FFD3C5F6E17D2382C1012D73703E035E3F1100245FDD4E08C8DC6EB5B'
    Confirm-BVHash (Join-Path $folder 'UnityEngine.dll') 'ADEC7F60E0024771165A254E4A3E1CDCD78612FC91F690212D621A65C2FB5D5D'
    Save-BVBackup $file "$sha.bak" $sha
    & $bvLink $file $bvRuntime $stage $folder
    if($LASTEXITCODE){throw 'No se pudo verificar el enlace visual.'}
    Confirm-BVHash $stage $bvMap[$sha]
}
