param([ValidateSet('Rendimiento','LuzSuave')][string]$Modo='Rendimiento')
$ErrorActionPreference='Stop'
$rules=Join-Path $PSScriptRoot 'Reglas.ps1'
if((Get-FileHash -LiteralPath $rules).Hash -ne '1B0CB49AE1C418522864A411ACE5C70C6EA6CBE48F6FCD6C613E57182F521B2D'){throw 'Reglas de JCBV modificadas.'}
. $rules
Confirm-BVClosed
Confirm-BVFolder $bvRoot
$path=Join-Path $bvRoot 'JCBV.ini'
$before=Get-BVHash $path
$ini=[IO.File]::ReadAllText($path)
$on=if($Modo -eq 'Rendimiento'){'1'}else{'0'}
foreach($key in 'QuitarDesenfoque','QuitarBloom','AlternarSombraLejana'){
    $pattern='(?im)^[ \t]*'+$key+'[ \t]*=[^\r\n]*'
    if([regex]::IsMatch($ini,$pattern)){
        $ini=[regex]::Replace($ini,$pattern,"$key=$on")
    }else{$ini+=[Environment]::NewLine+"$key=$on"}
}
[void][IO.Directory]::CreateDirectory($bvBackup)
Confirm-BVFolder $bvBackup
$tmp=Join-Path $bvRoot ([guid]::NewGuid().ToString('N')+'.tmp')
try{
    [IO.File]::WriteAllText($tmp,$ini,[Text.UTF8Encoding]::new($false))
    if($before -ne (Get-BVHash $tmp)){
        Confirm-BVClosed
        Confirm-BVHash $path $before
        $copy=Join-Path $bvBackup ('Efectos-'+[guid]::NewGuid().ToString('N')+'.ini')
        [IO.File]::Replace($tmp,$path,$copy)
    }
}finally{if([IO.File]::Exists($tmp)){[IO.File]::Delete($tmp)}}
Write-Host "JCBV 1.5 | $Modo | TAA y texturas del juego. El perfil Motor controla las distancias."
if($ini -match '(?im)^[ \t]*Perfil[ \t]*=[ \t]*Vanilla[ \t]*\r?$'){Write-Host 'Selecciona Natural Lite para ver los cambios.'}
