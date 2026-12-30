param(
    [ValidateSet('Estado','Instalar','Restaurar','Anterior','JCBP','JCQOL','JCMIC')]
    [string]$Accion='Estado',
    [ValidateSet(0,1,2,3,5)]
    [int]$Opcion=1
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$data=Join-Path $root 'TheForest_Data'
$managed=Join-Path $data 'Managed'
$game=Join-Path $managed 'Assembly-CSharp.dll'
$safe=Join-Path $PSScriptRoot 'Respaldo'
$original=Join-Path $safe 'Original.dll.bak'
$previous=Join-Path $safe 'Anterior.dll.bak'
$cecil=Join-Path $PSScriptRoot 'Codigo\Mono.Cecil.dll'
$unityHash='ADEC7F60E0024771165A254E4A3E1CDCD78612FC91F690212D621A65C2FB5D5D'
# Cada clave indica rendimiento (0/1), inventario (0/2/3/5) y calidad de vida (0/1).
$profiles=@{
    '151' = '87ACC39A97CA35C83C6EC7B1E411E63EBF59A991AD11F85BA76674515A0DADC9'
    '150' = '7E7E1206EAC8FBF2107360EAD9620DDF95399B54558C94310481FCC2D171E709'
    '131' = 'B67A4229C1EE3FAACA9D94F077F476C1DCD1637A1668E65047593BA506CD61B0'
    '130' = '6FC4A8C299C5894B6012DEFF6FC334F4E91CC59EB8650B382ACB2E38A24C420F'
    '121' = '7A83BAE9D6A8BD0A3A88D51CAFBBAF05E48AF17B43922649C80D37A1769FA575'
    '120' = 'A780163DE58F03E7F3E6FA7DE166906792E1242E88192EBDA4E4BC631275187E'
    '101' = '675CE4CC2845113132C96F8BBEDE7541E56029F4E590857796F73C0C792B6C71'
    '100' = '3E20EB0D48AF21FFB60DAECDAA8EC50427EB9F6389FAAE9C71E6AB4C350A7370'
    '051' = '3EE25C9E7B93AA2AFBBEB01A37107C5AF6F3021AC1EA1465A1B5A4389243CEBB'
    '050' = '1A654235B7B0C49D957D1A16555BE7EE1662B03C157EAA0E0F2933F2AF56E2DF'
    '031' = 'BED358F451FDC9319F09B8B65226B6FA94E1080B96F26493C575006D48F77AE1'
    '030' = '176060EAAF72657080CEAB0E0B6A721D0CABFF6A1114B5E91E4A68F67AA404A5'
    '021' = '8EF7D9480CA7E105DA7D68A48BF18A07511CB0B8AF28C54EDD3E1F15AC510150'
    '020' = '1F48CDF7C30C3FEBD35EF8F2B5246057111EF0D30C94B15A9BFB9F964968FBEF'
    '001' = '09EB175AC45AF58736D74618FF3473A9672516B5C29169981A0D104BBFF1252E'
    '000' = '3FCB3958D5C6A04C16B010A056BC0798EC4E1A4705CDC1E974D70BA2FB5C1C59'
}
$legacy=@{
    'B5FEA0A9DAD065A667466249EB2F1CA1440588097A1421924A4B2872217B1992' = '151'
    '418DFC1A86A7D6C0D68BB7A22E3B7D75070C40E7B8DF77CF43694C14A398563E' = '151'
    'CEA92E904DE3254615299DC0B51D40876D38A3413872220761B18E1309AE6936' = '151'
    'DFAAD3B4BE7072C744F30DE35CA101E3CA5FF2DB38696B8A4557A2B7EA4BF215' = '051'
    '95B4601A738EF11DC7EF70FE3163A84684F722960120AB125FA700C63F36CE43' = '151'
    'A7F46C91DBEC6C9529E96018E68C1661D77315731923B04F0FB3F34227396CD5' = '151'
    '2AC2214D543D429B08743699EA05EFCCE0ED6A1232A12D9CF78D34EABC862C3C' = '051'
    'C5F45003D099BFAA8080802BFDF5A45ADE403F832DD6DD7EA385A136424634CF' = '100'
    'FF9756A6C8515D862BBBEB121CB6732F908D5F6837C64C935AC0BBF89423F43A' = '120'
    'D9DB5E9908C6B82D8F9BC1FB2F956821C010E54C77BCC5232ECE0566749F3B95' = '130'
    'B688FCAB7A9D4496764A0E495CEFEDAD4FCD16448563EB0CD570305E8CFFACC9' = '150'
    '4C665B969B3C5A2B8274CD96FFAB4AC76150EC134C2713FB64AC882D879CEDA9' = '100'
    'B5E2DEBA15916D866E97FFBA4DC011160447DD833D1F815ECE624B410400A2A2' = '120'
    '23A99629DE250BF7DED61F30307BCD576FDAB1F55BA1BE5BE642F5E171B8C22B' = '130'
    '24123E9196024278F7BBB034A9CD3428C1B5C3666DAFA22175154E8F77D1A729' = '150'
    'C73E57EF16A72BCD75440EC54B169A4E9E86A7950FCD1537884C9D441D6963AD' = '020'
    'A75D346BD8E51D5769C20050AE3888A46A1F85EF1B93C381519376C773709FB5' = '030'
    '90B45DDDD302851E2595F020D72A384C05968CC37FAA5E5C514A0EB818C7AE00' = '050'
}
$sources=@{
    'JCMods\Codigo\JC.cs' = '7AAA22FF8FC88A86081002E68E35A44D6F7C6BBB1B4FEE6A0A6AA278F8DE02C3'
    'JCBP-Better Performance\Codigo\IrisXe.cs' = '95819391F9EFDFBAC7CDBA89214E1F0FE8F2424C4E15F6EFB288458EBD46BB40'
    'JCBP-Better Performance\Codigo\JCBP.cs' = 'AC0B118875CE68F286890BE63B7174A64935AE2A518161FAA021A9FAA3FCD4D7'
    'JCBP-Better Performance\Codigo\RenderMod.cs' = '37773EAEA485B12DE271DAA9FF34C6B6492FD9A2811C8611A56FCB5CD57D800A'
    'JCQOL-Quality of Life\Codigo\JCQOL.cs' = 'D957BD52A6638B0987DED8AEA90D4C09F6CD0F77AF700DEB1477F42F7DE03C58'
    'JCMIC-More item Cap\Codigo\JCMIC.cs' = '06C9356EB48E2211FB962D8FE3D1D28204F6C993DA64A821A8745ADB3FC150DC'
}
function Get-JCFileHash([string]$File) {
    $item=Get-Item -LiteralPath $File -Force
    if ($item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Se requiere un archivo normal sin enlaces en $File"
    }
    return (Get-FileHash -LiteralPath $File -Algorithm SHA256).Hash
}
function Assert-JCFile([string]$File,[string]$Expected) {
    if ((Get-JCFileHash $File) -ne $Expected) {throw "No se pudo verificar $File"}
}
function Assert-JCFolder([string]$Folder) {
    $item=Get-Item -LiteralPath $Folder -Force
    if (!$item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Se requiere una carpeta local sin enlaces en $Folder"
    }
}
function Assert-JCClosed {
    if (Get-Process -Name TheForest,TheForest32,TheForestVR -ErrorAction SilentlyContinue) {
        throw 'Cierra The Forest antes de cambiar los mods.'
    }
}
function Get-JCProfile([string]$Hash) {
    foreach($key in $profiles.Keys){ if ($profiles[$key] -eq $Hash){return $key} }
    if ($legacy.ContainsKey($Hash)) {return $legacy[$Hash]}
    throw 'No se reconoce la version o los mods de este juego. No se aplicaron cambios.'
}
function Show-JCProfile([string]$Hash) {
    $key=Get-JCProfile $Hash
    if($legacy.ContainsKey($Hash)){
        Write-Host "Version anterior a JC Mods 2.5. Perfil equivalente $key."
        return
    }
    $bp=if($key[0] -eq '1'){'activo'}else{'desactivado'}
    $mic=if($key[1] -eq '0'){'desactivado'}else{"$($key[1])x"}
    $qol=if($key[2] -eq '1'){'activo'}else{'desactivado'}
    Write-Host "JCBP-Better Performance   $bp"
    Write-Host "JCMIC-More item Cap.      $mic"
    Write-Host "JCQOL-Quality of Life     $qol"
}
$next=@{'1'='2EF1CA3222971165F9036953E1B0C2924D472ED26C15D519BD408CE662AFB4F3';'0'='A24E2F862432540E12BC8E6DD4113F5627FFFC665BA2A19BB865266823691BA7'}
$prepared=@{'151'='B4211CB3B5A982B7C4C405AE79A8DFE697CFFA25A7A1EF2759246A02D5B1DF16';'051'='5102FD09ACF712F934ADF36C8F41D8B102E71F1360F8D94B35ACC55CE775F654'}
$runtime=Join-Path $managed 'JCForest.dll'
$record=Join-Path $safe 'JCForest.sha256'
$prior=Join-Path $safe 'Antes-de-Suite.dll.bak'
$ini=Join-Path $PSScriptRoot 'Opciones.ini'
$values=[ordered]@{JCBH=1;JCSM=1;JCL=1;JCRR=1;JCAS=0;JCMIC=5;JCQOL=1;JCBP=1;JCCR=1}
$extra=@{
    'Suite\Perf24.cs' = '400689F43FEAFF12EF26B5995B202B4C8D95F05ED9BBEDC655B2919741A6B078'
    'Codigo\Enlazar.cs' = 'D56D041E0FE87212FF7F501F7AD6422F4C54DCCA5B1ACB1BB9093FEA44B4508C'
    'Suite\Inventario.cs' = '4ED8FD12054EF94B285FB651CDE9DCCFF20FD8FB356DF60A0B72B36F97E6243C'
    'Suite\JCAS.cs' = 'E161E2BDA3FB175C7BFB5C1071ADC0EFC34BC66D4001C703656F48524B108FE8'
    'Suite\JCBP.cs' = 'B5DF28243C00B605182760F624AB99180A6AA5E1BD7A3079C7D463FD2DD852E5'
    'Suite\Mundo.cs' = '0A37EE7D32E9B4F752D47292A2E64625295DD8B9F94BA205BED2B85C2BF0884F'
    'Suite\Opciones.cs' = '7E08B64E4FA13C4B43CC5EC8A1B193170EEC8CCB71493C4DFA6EB707BAE73423'
}
function Get-JCBase([string]$hash) {
    if($hash -eq $next['1']){return '1'}
    if($hash -eq $next['0']){return '0'}
    return ''
}
function Save-JCOptions {
    $lines=foreach($key in $values.Keys){"$key=$($values[$key])"}
    [IO.File]::WriteAllLines($ini,[string[]]$lines,[Text.Encoding]::ASCII)
}
function Show-JCSuite([string]$hash){
    $perf=Get-JCBase $hash
    if($perf -eq ''){Show-JCProfile $hash;return}
    Assert-JCFile $runtime ([IO.File]::ReadAllText($record).Trim())
    Write-Host "JC Mods 2.5   |   Interfaz original"
    $bp=if($perf -eq '1'){'activo'}else{'desactivado'}
    Write-Host "JCBP-Better Performance   $bp"
    Write-Host "JCMIC-More item Cap.      $($values.JCMIC)x"
    Write-Host "JCQOL $($values.JCQOL)   JCL $($values.JCL)"
    Write-Host "JCBH $($values.JCBH)    JCSM $($values.JCSM)    JCRR $($values.JCRR)    JCAS $($values.JCAS) min    JCCR $($values.JCCR)"
}
function Invoke-JCMods {
    foreach($folder in @($PSScriptRoot,$data,$managed)){Assert-JCFolder $folder}
    $installed=Get-JCFileHash $game
    $perf=Get-JCBase $installed
    $active=$perf -ne ''
    if(!$active){
        $old=Get-JCProfile $installed
        $perf=$old.Substring(0,1)
        if($old.Substring(1,1) -ne '0'){$values.JCMIC=[int]$old.Substring(1,1)}
    }
    if([IO.File]::Exists($ini)){
        $null=Get-JCFileHash $ini
        foreach($line in [IO.File]::ReadAllLines($ini)){
            if($line -match '^([A-Z]+)=([0-9]+)$' -and $values.Contains($Matches[1])){$values[$Matches[1]]=[int]$Matches[2]}
        }
    }
    if([IO.Directory]::Exists($safe)){Assert-JCFolder $safe}
    if($Accion -eq 'Estado'){
        Show-JCSuite $installed
        if($active){Assert-JCFile $original $profiles['000'];$null=Get-JCProfile (Get-JCFileHash $prior);Write-Host 'Copias verificadas.'}
        return
    }
    Assert-JCClosed
    Assert-JCFile (Join-Path $managed 'UnityEngine.dll') $unityHash
    if(![IO.Directory]::Exists($safe)){[void][IO.Directory]::CreateDirectory($safe)}
    Assert-JCFolder $safe
    if(![IO.File]::Exists($original)){
        $base=if($installed -eq $profiles['000']){$game}
          elseif($perf -eq '1'){Join-Path $root 'Optimizacion\Mod\Assembly-CSharp.dll.original'}
          else {Join-Path $root 'Backpack\Assembly-CSharp.dll.before-Original'}
        Assert-JCFile $base $profiles['000']
        [IO.File]::Copy($base,$original,$false)
    }
    Assert-JCFile $original $profiles['000']
    if([IO.File]::Exists($runtime)){
        if(![IO.File]::Exists($record)){throw 'Ya existe otro JCForest.dll. Se conserva sin cambios.'}
        Assert-JCFile $runtime ([IO.File]::ReadAllText($record).Trim())
    }
    if(![IO.File]::Exists($prior)){
        if($active){throw 'Falta el respaldo de la version previa.'}
        [IO.File]::Copy($game,$prior,$false)
    }
    $null=Get-JCProfile (Get-JCFileHash $prior)
    $oldFactor=$values.JCMIC
    $restore=$null
    switch($Accion){
        'Instalar' { $perf='1'; $values.JCQOL=1; if($values.JCMIC -eq 1){$values.JCMIC=5} }
        'Restaurar' { $restore=$original }
        'Anterior' { $restore=$prior }
        'JCBP'  { $perf=[string][int]($Opcion -ne 0);$values.JCBP=[int]$perf }
        'JCQOL' { $values.JCQOL=[int]($Opcion -ne 0) }
        'JCMIC' { if(!$Opcion){$values.JCMIC=1}elseif($Opcion -gt 1){$values.JCMIC=$Opcion}elseif($values.JCMIC -eq 1){$values.JCMIC=5} }
    }
    if($restore -or $values.JCMIC -lt $oldFactor){Write-Warning 'Aparta los objetos sobrantes antes de cargar con menor capacidad.'}
    $wanted=if($restore){Get-JCFileHash $restore}else{$next[$perf]}
    if($installed -eq $wanted -and ($restore -or [IO.File]::Exists($runtime))){
        if(!$restore){Save-JCOptions}
        Show-JCSuite $wanted;return
    }
    $work=Join-Path $PSScriptRoot ('build-'+[Guid]::NewGuid().ToString('N').Substring(0,10))
    [void](New-Item -ItemType Directory -Path $work)
    $candidate=Join-Path $work 'Final.dll'
    $changed=Join-Path $work 'Cambio.dll'
    $lib=Join-Path $work 'Mono.Cecil.dll'
    $plugin=Join-Path $work 'JCForest.dll'
    $oldPlugin=Join-Path $work 'Runtime.bak'
    $keep=$false
    try {
        if($restore){[IO.File]::Copy($restore,$candidate,$false)}
        else {
            Assert-JCFile $cecil 'C41BDB9FFD3C5F6E17D2382C1012D73703E035E3F1100245FDD4E08C8DC6EB5B'
            foreach($name in $extra.Keys){Assert-JCFile (Join-Path $PSScriptRoot $name) $extra[$name]}
            $files=foreach($name in ($sources.Keys | Sort-Object)){
                $path=Join-Path $root $name
                Assert-JCFile $path $sources[$name]
                $path
            }
            $compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
            [IO.File]::Copy($cecil,$lib,$false)
            $refs=foreach($name in 'mscorlib','System','System.Core','UnityEngine','Assembly-CSharp','Assembly-CSharp-firstpass','bolt','bolt.user','Rewired_Core','TheForest.Commons','TheForest.Modding'){"/reference:$managed\$name.dll"}
            $rtFiles=foreach($name in ($extra.Keys | Sort-Object)){if($name -like 'Suite\*'){Join-Path $PSScriptRoot $name}}
            & $compiler /nologo /noconfig /nostdlib /codepage:65001 /target:library /optimize+ "/out:$plugin" $refs $rtFiles
            if($LASTEXITCODE){throw 'Error de compilacion de JCForest.'}
            $baseKey=$perf+'51'
            if($installed -eq $prepared[$baseKey]){$inputFile=$game}
            elseif((Get-JCFileHash $prior) -eq $prepared[$baseKey]){$inputFile=$prior}
            else {
                $baseTool=Join-Path $work 'Base.exe'
                & $compiler /nologo /target:exe /platform:x64 /optimize+ /main:JC "/reference:$lib" "/out:$baseTool" $files
                if($LASTEXITCODE){throw 'Error del compilador base.'}
                & $baseTool $original $work $managed $baseKey | Out-Null
                if($LASTEXITCODE){throw 'Error del perfil base.'}
                $inputFile=Join-Path $work "$baseKey.dll"
            }
            Assert-JCFile $inputFile $prepared[$baseKey]
            $tool=Join-Path $work 'Enlazar.exe'
            $perfPatch=Join-Path $root 'JCBP-Better Performance\Codigo\Perf24.cs'
            Assert-JCFile $perfPatch 'E779EB781207CC210ABA45D2BDA9AD71EFBB0A48D33954CC679100FCDAC61D36'
            $extraPatch=Join-Path $root 'JCBP-Better Performance\Codigo\Perf25.cs'
            Assert-JCFile $extraPatch '07C5CED6D959DF678AC22A70BDE3F6C0C199B41CDC26E0550D401B8521C8AF6D'
            & $compiler /nologo /target:exe /platform:x64 /optimize+ /main:Enlazar "/reference:$lib" "/out:$tool" (Join-Path $PSScriptRoot 'Codigo\Enlazar.cs') (Join-Path $root 'JCBP-Better Performance\Codigo\IrisXe.cs') $perfPatch $extraPatch
            if($LASTEXITCODE){throw 'Error del compilador de extensiones.'}
            & $tool $inputFile $plugin $candidate $managed $perf
            if($LASTEXITCODE){throw 'Error de enlace.'}
        }
        Assert-JCFile $candidate $wanted
        Assert-JCClosed
        Assert-JCFile $game $installed
        $keep=$true
        $had=[IO.File]::Exists($runtime)
        $replaced=$false
        $loaded=$false
        try{
            if(!$restore){
                $pluginHash=Get-JCFileHash $plugin
                if($had){[IO.File]::Replace($plugin,$runtime,$oldPlugin)}else{[IO.File]::Move($plugin,$runtime)}
                $loaded=$true
                Assert-JCFile $runtime $pluginHash
            }
            [IO.File]::Replace($candidate,$game,$changed)
            $replaced=$true
            Assert-JCFile $changed $installed
            Assert-JCFile $game $wanted
            if(!$restore){
                Save-JCOptions
                [IO.File]::WriteAllText($record,$pluginHash)
            }elseif($had){[IO.File]::Move($runtime,$oldPlugin)}
        }catch{
            if($replaced){[IO.File]::Replace($changed,$game,$candidate)}
            if($loaded){
                if($had){[IO.File]::Replace($oldPlugin,$runtime,$plugin)}
                else{[IO.File]::Move($runtime,$plugin)}
            }
            $keep=$false
            throw
        }
        $keep=$false
        Show-JCSuite $wanted
    }finally{
        if($keep){Write-Warning "Copia de recuperacion en $work"}
        else{
            foreach($name in 'Enlazar.exe','Base.exe','Final.dll','Final.dll.audit','051.dll','151.dll','Render.dll','Iris.dll','JCForest.dll','Runtime.bak','Cambio.dll','Mono.Cecil.dll'){
                $path=Join-Path $work $name
                if([IO.File]::Exists($path)){[IO.File]::Delete($path)}
            }
            [IO.Directory]::Delete($work,$false)
        }
    }
}
try{Invoke-JCMods}catch{[Console]::Error.WriteLine($_.Exception.Message);exit 1}
exit 0

