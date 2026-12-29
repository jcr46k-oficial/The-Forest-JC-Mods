param(
    [ValidateSet('Activar','Desactivar','Estado')]
    [string]$Accion='Estado'
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$data=Join-Path $root 'TheForest_Data'
$asset=Join-Path $data 'globalgamemanagers'
$backup=Join-Path $PSScriptRoot 'globalgamemanagers.original'
$original='CA21567D2DE89AF511699EB2A510F9CAE0996ECEF49D7D8E5BC032EBE8C768AB'
$borderless='C9D9BD83BB09BCBFBD260A17072802F28032F89BDEAA048EC7B1937EB90CF030'

function Get-JCBSHash([string]$Path) {
    $file=Get-Item -LiteralPath $Path -Force
    if ($file.PSIsContainer -or ($file.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Se requiere un archivo normal sin enlaces en $Path"
    }
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash
}
function Assert-JCBSHash([string]$Path,[string]$Expected) {
    if ((Get-JCBSHash $Path) -ne $Expected) {throw "No se pudo verificar $Path"}
}
function Assert-JCBSClosed {
    if (Get-Process -Name TheForest -ErrorAction SilentlyContinue) {
        throw 'Cierra The Forest antes de cambiar el modo de pantalla.'
    }
}
function Get-JCBSSettings([byte[]]$Bytes) {
    # Unity 5.6.5p4, SerializedFile v17. Class 129, first object.
    # All inputs are restricted to the two complete SHA-256 hashes above.
    if ($Bytes.Length -ne 6151292 -or [Text.Encoding]::ASCII.GetString($Bytes,20,7) -ne '5.6.5p4' -or
        $Bytes[11] -ne 17 -or $Bytes[16] -ne 0 -or [BitConverter]::ToInt32($Bytes,28) -ne 19 -or
        $Bytes[32] -ne 0 -or [BitConverter]::ToInt32($Bytes,33) -ne 18 -or
        [BitConverter]::ToInt32($Bytes,37) -ne 129 -or [BitConverter]::ToInt64($Bytes,456) -ne 1 -or
        [BitConverter]::ToInt32($Bytes,468) -ne 586 -or [BitConverter]::ToInt32($Bytes,472) -ne 0) {
        throw 'Estructura de PlayerSettings no compatible.'
    }
    $start=($Bytes[12]*16777216+$Bytes[13]*65536+$Bytes[14]*256+$Bytes[15])+[BitConverter]::ToInt32($Bytes,464)
    if ($start -ne 4096 -or [Text.Encoding]::ASCII.GetString($Bytes,($start+40),3) -ne 'SKS' -or
        [Text.Encoding]::ASCII.GetString($Bytes,($start+48),9) -ne 'TheForest' -or
        [BitConverter]::ToInt32($Bytes,($start+164)) -ne 1 -or
        [BitConverter]::ToInt32($Bytes,($start+260)) -ne 6 -or
        [BitConverter]::ToInt32($Bytes,($start+336)) -ne 25) {
        throw 'No coinciden los datos del juego.'
    }
    # Relative offsets in this specific Windows release layout, not generic Unity offsets.
    return @{visibleInBackground=($start+375);d3d9FullscreenMode=($start+388);d3d11FullscreenMode=($start+392)}
}
function Show-JCBS([string]$Hash){
    if ($Hash -eq $borderless) {
        Write-Host 'JCBS-Borderless Fullscreen   ACTIVO'
        Write-Host 'Pantalla completa de Unity en ventana sin bordes (DirectX 9 y 11).'
        Write-Host 'El juego se mantiene visible al perder el foco.'
    }else{
        Write-Host 'JCBS-Borderless Fullscreen   DESACTIVADO'
        Write-Host 'Se usa el modo de pantalla original del juego.'
    }
    if ([IO.File]::Exists($backup)){Write-Host 'Copia original verificada.'}
    # Only read the saved preferences. Never override the desktop or the user's resolution.
    $key=[Microsoft.Win32.Registry]::CurrentUser.OpenSubKey('Software\SKS\TheForest',$false)
    if($null -ne $key){
        try {
            $width=$key.GetValue('Screenmanager Resolution Width_h182942802',0)
            $height=$key.GetValue('Screenmanager Resolution Height_h2627697771',0)
            $full=$key.GetValue('Screenmanager Is Fullscreen mode_h3981298716',-1)
            if($width -gt 0 -and $height -gt 0){Write-Host "Resolucion guardada del juego   $width x $height"}
            if($Hash -eq $borderless -and $full -eq 0){
                Write-Host 'Activa Pantalla completa en el juego para usar JCBS.'
            }
        }finally{$key.Close()}
    }
}
function Invoke-JCBS {
    foreach($path in @($PSScriptRoot,$data)){
        if(!(Test-Path -LiteralPath $path -PathType Container)){throw 'Coloca la carpeta de JCBS junto a TheForest.exe.'}
        if((Get-Item -LiteralPath $path -Force).Attributes -band [IO.FileAttributes]::ReparsePoint){
            throw "Carpeta de juego no compatible en $path"
        }
    }
    $current=Get-JCBSHash $asset
    if($current -notin @($original,$borderless)){throw 'Version de juego o archivo desconocido. No se hicieron cambios.'}
    $bytes=[IO.File]::ReadAllBytes($asset)
    $fields=Get-JCBSSettings $bytes
    $state=[int]($current -eq $borderless)
    if($bytes[$fields.visibleInBackground] -ne $state -or
        [BitConverter]::ToInt32($bytes,$fields.d3d9FullscreenMode) -ne $state -or
        [BitConverter]::ToInt32($bytes,$fields.d3d11FullscreenMode) -ne $state){
        throw 'Los modos de pantalla no coinciden con el perfil.'
    }
    if([IO.File]::Exists($backup)){Assert-JCBSHash $backup $original}
    if($Accion -eq 'Estado'){
        Show-JCBS $current
        if($state -and ![IO.File]::Exists($backup)){Write-Warning 'Falta el respaldo. Desactivar puede reconstruir el original verificado.'}
        return
    }
    $wanted=if($Accion -eq 'Activar'){$borderless}else{$original}
    if($current -eq $wanted){Show-JCBS $current;Write-Host 'Sin cambios.';return}
    Assert-JCBSClosed
    if($wanted -eq $borderless -and ![IO.File]::Exists($backup)){
        [IO.File]::Copy($asset,$backup,$false)
        Assert-JCBSHash $backup $original
    }
    # 0 = exclusive, 1 = fullscreen window. The remaining three bytes of
    # each little-endian enum are zero in both versions.
    $value=[byte]($wanted -eq $borderless)
    foreach($offset in $fields.Values){$bytes[$offset]=$value}
    $id=[Guid]::NewGuid().ToString('N')
    $stage=Join-Path $PSScriptRoot "$id.nuevo"
    $old=Join-Path $PSScriptRoot "$id.previo"
    $success=$false
    try {
        $stream=[IO.File]::Open($stage,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::None)
        try{$stream.Write($bytes,0,$bytes.Length);$stream.Flush($true)}finally{$stream.Dispose()}
        Assert-JCBSHash $stage $wanted
        Assert-JCBSClosed
        Assert-JCBSHash $asset $current
        [IO.File]::Replace($stage,$asset,$old)
        try {
            Assert-JCBSHash $old $current
            Assert-JCBSHash $asset $wanted
            $success=$true
        }catch{
            [IO.File]::Replace($old,$asset,$stage)
            throw 'La verificacion fallo. Se recupero el estado anterior.'
        }
    }finally{
        if([IO.File]::Exists($stage)){[IO.File]::Delete($stage)}
        if($success -and [IO.File]::Exists($old)){[IO.File]::Delete($old)}
        elseif([IO.File]::Exists($old)){Write-Warning "Se conserva el archivo previo en $old"}
    }
    Show-JCBS $wanted
}
try{Invoke-JCBS}catch{[Console]::Error.WriteLine($_.Exception.Message);exit 1}
exit 0
