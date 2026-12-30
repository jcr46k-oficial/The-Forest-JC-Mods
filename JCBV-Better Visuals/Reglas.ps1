# JCBV 1.5. Solo bases conocidas de The Forest x64 y JC Mods 2.5.
$bvRoot=$PSScriptRoot
$bvBackup=Join-Path $bvRoot 'Respaldo'
$bvFiles=Join-Path $bvRoot 'Bin'
$bvRuntime=Join-Path $bvFiles 'JCBV.dll'
$bvLink=Join-Path $bvFiles 'EnlazarVisual.exe'
$bvMap=@{
'3FCB3958D5C6A04C16B010A056BC0798EC4E1A4705CDC1E974D70BA2FB5C1C59'='D921875E39FBB2BCB389BD3C60BDC6214662FE348CCFFAAD37DCF6C09990409F'
'A24E2F862432540E12BC8E6DD4113F5627FFFC665BA2A19BB865266823691BA7'='B068B3A0F58CD7299ACF576882DBBD81CAB0E6B911E1E2B9FD9E34C653AF1BE1'
'2EF1CA3222971165F9036953E1B0C2924D472ED26C15D519BD408CE662AFB4F3'='0192621667E4D7F615112E2E166E4DC1CC521E370C09C0E05D606BB8BFDD9EE5'
}
$bvSha='E4EAE3E244F539D5F83DE0A02B6A8A9B86EBB39232D55D72C7E1091192849159'
$bvToolSha='9E9A340BB71EE273DBE3171AD48675692E29F14D418FE74F25B477CD4641F915'
$bvManagerSha='E7AC6F679799C37532CBA1709CAFFEE0F50CFD3220D327E92EB63079773C5215'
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
    if(!$bvMap.ContainsKey($sha)){throw 'Base incompatible con JCBV 1.5.'}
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
