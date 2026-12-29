param(
    [ValidateSet('Instalar','Desinstalar','Estado','Perfil')][string]$Accion='Estado',
    [ValidateSet('NaturalLite','NaturalEnhanced','Experimental','Vanilla')][string]$Perfil='NaturalLite'
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$bvRulesSha='692BF10A3B74A796F0CF1E37DE0FA565ACE94A2D318A0F37AA30C66B016DDA7C'
$rules=Join-Path $PSScriptRoot 'Reglas.ps1'
if((Get-FileHash -LiteralPath $rules -Algorithm SHA256).Hash -ne $bvRulesSha){throw 'Reglas de JCBV modificadas.'}
. $rules
$root=Split-Path -Parent $bvRoot
$managed=Join-Path $root 'TheForest_Data\Managed'
$game=Join-Path $managed 'Assembly-CSharp.dll'
$runtime=Join-Path $managed 'JCBV.dll'
$ini=Join-Path $bvRoot 'JCBV.ini'
$manager=Join-Path $root 'JCMods\Gestionar.ps1'
$oldManager=Join-Path $bvBackup 'Gestionar.25.ps1.bak'
function Show-BVState {
    $actual=Get-BVHash $game
    $base=Get-BVBase $actual
    if($actual -eq $base){
        if($bvMap.ContainsKey($base)){Write-Host 'JCBV sin enlazar. Base compatible.'}
        else{Write-Host "JCBV sin enlazar. Base no reconocida $actual"}
        return
    }
    Confirm-BVHash (Join-Path $bvBackup "$base.bak") $base
    Confirm-BVHash $runtime $bvSha
    $setting=[IO.File]::ReadAllLines($ini) | Where-Object {$_ -match '^\s*Perfil\s*='} | Select-Object -Last 1
    Write-Host "JCBV-Better Visuals 1.1.1 | $setting | DLL y respaldo verificados"
    Write-Host "Base $base"
    Write-Host "Juego $actual"
}
function Set-BVProfile {
    $before=Get-BVHash $ini
    $s=[IO.File]::ReadAllText($ini)
    if($s -notmatch '(?im)^\s*Perfil\s*='){throw 'Falta la linea Perfil en JCBV.ini.'}
    $s=[regex]::Replace($s,'(?im)^[ \t]*Perfil[ \t]*=[^\r\n]*',"Perfil=$Perfil")
    $temp=Join-Path $bvRoot ([guid]::NewGuid().ToString('N')+'.tmp')
    [IO.File]::WriteAllText($temp,$s,[Text.UTF8Encoding]::new($false))
    Confirm-BVHash $ini $before
    Confirm-BVClosed
    [IO.File]::Replace($temp,$ini,(Join-Path $bvBackup "Perfil-$before.ini"))
    Write-Host "Seleccionado $Perfil"
}
function Get-BVAdapter([string]$source) {
    $start=@'
    # JCBV 1.1. Mantener la identidad logica del gestor y verificar aparte la imagen enlazada.
    $bvModule=Join-Path $root 'JCBV-Better Visuals\Reglas.ps1'
    Assert-JCFile $bvModule '@RULE@'
    . $bvModule
    $physical=Get-JCFileHash $game
    $installed=Get-BVBase $physical
    $layer=$installed -ne $physical
    $bareGame=$game
    if($layer){
        $bareGame=Join-Path $bvBackup "$installed.bak"
        Confirm-BVHash $bareGame $installed
        Confirm-BVHash (Join-Path $managed 'JCBV.dll') $bvSha
        Write-Host 'JCBV-Better Visuals 1.1.1   instalado'
        if($Accion -in 'Restaurar','Anterior'){
            $visual=Join-Path $bvRoot 'Visual.ps1'
            Confirm-BVHash $visual '@VISUAL@'
            & "$PSHOME\powershell.exe" -NoProfile -NonInteractive -File $visual -Accion Desinstalar
            if($LASTEXITCODE){throw 'No se pudo retirar JCBV.'}
            Assert-JCFile $game $installed
            $physical=$installed
            $layer=$false
            $bareGame=$game
        }
    }
'@
    $stage=@'
        Assert-JCFile $candidate $wanted
        $finalHash=$wanted
        if($layer -and !$restore){
            $built=Join-Path $work 'Visual.tmp'
            try{
                New-BVAssembly $candidate $wanted $built $managed
                $finalHash=$bvMap[$wanted]
                [IO.File]::Copy($built,$candidate,$true)
                Assert-JCFile $candidate $finalHash
            }finally{if([IO.File]::Exists($built)){[IO.File]::Delete($built)}}
        }
'@
    $start=$start.Replace('@RULE@',$bvRulesSha).Replace('@VISUAL@',(Get-BVHash $PSCommandPath))
    $s=[IO.File]::ReadAllText($source)
    $s=$s.Replace('if($installed -eq $profiles[''000'']){$game}','if($installed -eq $profiles[''000'']){$bareGame}')
    $s=$s.Replace('[IO.File]::Copy($game,$prior,$false)','[IO.File]::Copy($bareGame,$prior,$false)')
    $s=$s.Replace('        Assert-JCFile $candidate $wanted',$stage)
    $s=$s.Replace('        Assert-JCFile $game $installed','        Assert-JCFile $game $physical')
    $s=$s.Replace('    $installed=Get-JCFileHash $game',$start)
    $s=$s.Replace('Assert-JCFile $changed $installed','Assert-JCFile $changed $physical')
    $s=$s.Replace('Assert-JCFile $game $wanted','Assert-JCFile $game $finalHash')
    return $s
}

function Invoke-BV {
    Confirm-BVFolder $bvRoot
    Confirm-BVFolder $managed
    if($Accion -eq 'Estado'){Show-BVState;return}
    Confirm-BVClosed
    [void][IO.Directory]::CreateDirectory($bvBackup)
    Confirm-BVFolder $bvBackup
    if($Accion -eq 'Perfil'){Set-BVProfile;return}
    $actual=Get-BVHash $game
    $base=Get-BVBase $actual
    $add=$Accion -eq 'Instalar'
    if($add -and $base -ne $actual){Show-BVState;return}
    if(!$add -and $base -eq $actual){Show-BVState;return}
    if(!$bvMap.ContainsKey($base)){throw 'Version de juego o mezcla de mods desconocida.'}
    if([IO.File]::Exists($runtime)){Confirm-BVHash $runtime $bvSha}
    $work=Join-Path $bvBackup ('Etapa-'+[guid]::NewGuid().ToString('N').Substring(0,10))
    [void][IO.Directory]::CreateDirectory($work)
    $candidate=Join-Path $work 'Nuevo.dll'
    $aux=Join-Path $work 'JCBV.dll'
    $script=Join-Path $work 'Gestionar.ps1'
    $prevScript=Join-Path $work 'Anterior.ps1'
    $old=Join-Path $work 'Anterior.dll'
    $useManager=$false
    if([IO.File]::Exists($manager)){
        Confirm-BVFolder (Split-Path -Parent $manager)
        $found=Get-BVHash $manager
        if($add -and $found -eq $bvManagerSha){Save-BVBackup $manager 'Gestionar.25.ps1.bak' $bvManagerSha}
        if([IO.File]::Exists($oldManager)){
            Confirm-BVHash $oldManager $bvManagerSha
            $text=(Get-BVAdapter $oldManager).Replace([string][char]13,'').Replace([string][char]10,([string][char]13+[char]10))
            [IO.File]::WriteAllText($script,$text,[Text.UTF8Encoding]::new($false))
            $adapted=Get-BVHash $script
            if($found -notin $bvManagerSha,$adapted){throw 'Gestionar.ps1 no coincide con la version respaldada.'}
            if(!$add){[IO.File]::Copy($oldManager,$script,$true)}
            $wantScript=Get-BVHash $script
            $useManager=$wantScript -ne $found
        }elseif($add){throw 'El gestor encontrado no corresponde a JC Mods 2.5.'}
    }
    if($add){
        $null=Get-BVHash $ini
        New-BVAssembly $game $base $candidate $managed
        $wanted=$bvMap[$base]
        [IO.File]::Copy($bvRuntime,$aux,$false)
        Confirm-BVHash $aux $bvSha
    }else{
        $source=Join-Path $bvBackup "$base.bak"
        Confirm-BVHash $source $base
        [IO.File]::Copy($source,$candidate,$false)
        $wanted=$base
    }
    Confirm-BVClosed
    Confirm-BVHash $candidate $wanted
    Confirm-BVHash $game $actual
    $changed=$false
    $added=$false
    $moved=$false
    $swapped=$false
    try {
        if($add -and ![IO.File]::Exists($runtime)){
            [IO.File]::Move($aux,$runtime)
            $added=$true
        }
        if($add){Confirm-BVHash $runtime $bvSha}
        if($useManager){
            Confirm-BVHash $manager $found
            [IO.File]::Replace($script,$manager,$prevScript)
            $swapped=$true
            Confirm-BVHash $manager $wantScript
        }
        [IO.File]::Replace($candidate,$game,$old)
        $changed=$true
        Confirm-BVHash $old $actual
        Confirm-BVHash $game $wanted
        if(!$add -and [IO.File]::Exists($runtime)){
            [IO.File]::Move($runtime,$aux)
            $moved=$true
        }
    } catch {
        if($moved){[IO.File]::Move($aux,$runtime)}
        if($changed){[IO.File]::Replace($old,$game,$candidate)}
        if($swapped){[IO.File]::Replace($prevScript,$manager,$script)}
        if($added){[IO.File]::Move($runtime,$aux)}
        throw
    }
    foreach($f in $aux,$old,$prevScript,$script){if([IO.File]::Exists($f)){[IO.File]::Delete($f)}}
    [IO.Directory]::Delete($work,$false)
    Show-BVState
}
try{Invoke-BV}catch{[Console]::Error.WriteLine($_.Exception.Message);exit 1}
exit 0
