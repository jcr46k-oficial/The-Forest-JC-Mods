$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
function Assert-RealJCPath([string]$Path) {
    $i=Get-Item -LiteralPath $Path -Force
    if($i.Attributes -band [IO.FileAttributes]::ReparsePoint){throw "No se admiten enlaces en $Path"}
}
function Assert-JCIdle {
    if(Get-Process -Name TheForest,TheForest32,TheForestVR -ErrorAction SilentlyContinue){throw 'Cierra The Forest antes de recuperar una copia.'}
}
function Copy-JCAutosave {
    Assert-JCIdle
    $path=Join-Path $PSScriptRoot Guardados
    if(!(Test-Path -LiteralPath $path)){Write-Host 'Todavia no hay copias de JCAS.';return}
    Assert-RealJCPath $path
    $files=@('__RESUME__','info','difficulty')
    $choices=@(foreach($set in Get-ChildItem -LiteralPath $path -Directory){
        if($set.Name -notmatch '^(\d+)_SinglePlayer_(Slot[1-5])$'){continue}
        $id=$Matches[1];$slot=$Matches[2]
        Assert-RealJCPath $set.FullName
        foreach($copy in Get-ChildItem -LiteralPath $set.FullName -Directory){
            if($copy.Name -notmatch '^Copia[1-3]$'){continue}
            Assert-RealJCPath $copy.FullName
            $ok=$true
            foreach($name in $files){
                $f=Join-Path $copy.FullName $name
                if(![IO.File]::Exists($f) -or (Get-Item -LiteralPath $f).Length -lt 1){$ok=$false;break}
                Assert-RealJCPath $f
            }
            if($ok){[pscustomobject]@{Id=$id;Slot=$slot;File=$copy.FullName;Date=(Get-Item -LiteralPath (Join-Path $copy.FullName '__RESUME__')).LastWriteTime}}
        }
    })
    if(!$choices.Count){Write-Host 'No hay copias completas de un jugador.';return}
    $choices=@($choices|Sort-Object Date -Descending)
    for($k=0;$k -lt $choices.Count;$k++){Write-Host "$($k+1)   $($choices[$k].Date)   $($choices[$k].Slot)"}
    $answer=Read-Host 'Numero de la copia a recuperar (Enter para cancelar)'
    if($answer -notmatch '^\d+$' -or [int]$answer -lt 1 -or [int]$answer -gt $choices.Count){return}
    $chosen=$choices[([int]$answer-1)]
    $base=Join-Path $env:USERPROFILE 'AppData\LocalLow\SKS\TheForest'
    $user=Join-Path $base $chosen.Id
    $single=Join-Path $user 'SinglePlayer'
    foreach($folder in $base,$user,$single){Assert-RealJCPath $folder}
    $empty=@(1..5 | Where-Object {!(Test-Path -LiteralPath (Join-Path $single "Slot$_"))})
    if(!$empty.Count){throw 'No hay ranuras libres. No se ha sobrescrito nada.'}
    $n=Read-Host "Elige una ranura vacia ($($empty -join ', ')) o Enter para cancelar"
    if($n -notmatch '^[1-5]$' -or [int]$n -notin $empty){return}
    $target=Join-Path $single "Slot$n"
    $staging=Join-Path $single ('JC-recuperando-'+[Guid]::NewGuid().ToString('N'))
    [void](New-Item -ItemType Directory -Path $staging)
    foreach($name in $files){
        $source=Join-Path $chosen.File $name
        $dest=Join-Path $staging $name
        [IO.File]::Copy($source,$dest,$false)
        if((Get-FileHash -LiteralPath $source).Hash -ne (Get-FileHash -LiteralPath $dest).Hash){throw 'Error al verificar la copia.'}
    }
    Assert-JCIdle
    [IO.Directory]::Move($staging,$target)
    Write-Host "Copia recuperada en Slot$n. Puede aparecer sin miniatura."
}
try{Copy-JCAutosave}catch{[Console]::Error.WriteLine($_.Exception.Message);exit 1}
