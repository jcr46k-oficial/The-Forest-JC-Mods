param([string]$Carpeta=$PSScriptRoot)
$ErrorActionPreference='Stop'
$reports=foreach($file in (Get-ChildItem -LiteralPath $Carpeta -File -Filter 'Muestra-*.csv' | Sort-Object Name)){
    try{
        $lines=[IO.File]::ReadAllLines($file.FullName)
        if($lines.Count -ne 3602 -or $lines[1] -ne 'ms,altura,cueva,cobertura,lluvia,ev'){throw 'Captura incompleta'}
        $ms=New-Object 'Double[]' 3600
        $total=0.0
        $jumps=0
        for($i=0;$i -lt 3600;$i++){
            $val=[double]::Parse($lines[$i+2].Split(',')[0],[Globalization.CultureInfo]::InvariantCulture)
            if(!($val -gt 0) -or [double]::IsInfinity($val)){throw 'Intervalo no valido'}
            if($i -gt 0 -and [Math]::Abs($val-$ms[$i-1]) -gt 8){$jumps++}
            $ms[$i]=$val
            $total+=$val
        }
        [Array]::Sort($ms)
        $tail=0.0
        for($i=3564;$i -lt 3600;$i++){$tail+=$ms[$i]}
        Write-Host $lines[0]
        [pscustomobject]@{
            Archivo=$file.Name; Media_ms=[Math]::Round($total/3600,3)
            P95_ms=[Math]::Round($ms[3419],3);P99_ms=[Math]::Round($ms[3563],3)
            FPS=[Math]::Round(3600000/$total,2);Low1=[Math]::Round(36000/$tail,2); Saltos8ms=$jumps
        }
    } catch{Write-Warning ($file.Name+' '+$_.Exception.Message)}
}
if(!$reports){Write-Host 'Sin muestras validas. Lee PRUEBAS.md para activar Diagnostico.';return}
$reports | Format-Table -AutoSize | Out-String -Width 175 | Write-Host
Write-Host 'Low1 usa el promedio de los 36 intervalos mas lentos. Saltos8ms cuenta cambios mayores de 8 ms entre cuadros.'
