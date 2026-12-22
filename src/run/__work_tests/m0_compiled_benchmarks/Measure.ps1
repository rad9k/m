param(
    [ValidateRange(1, 99)][int]$Launches = 3,
    [string[]]$Samples = @('Query', 'ChordProgressionGenerator', 'HarmonyMelodyTimeGenerator',
        'SimpleTransformer', 'OnlineRetail', 'OnlineRetailDB', 'Synthetic')
)

# Build in Release before running. Each pair gets fresh stores and a cold IL cache.
$ErrorActionPreference = 'Stop'
$assembly = Join-Path $PSScriptRoot 'bin/Release/net10.0/m0_graph_benchmarks.dll'
$culture = [Globalization.CultureInfo]::InvariantCulture
function Median([double[]]$values) {
    $ordered = @($values | Sort-Object)
    return ($ordered[[Math]::Floor(($ordered.Count - 1) / 2)] + $ordered[[Math]::Floor($ordered.Count / 2)]) / 2
}

foreach ($sample in $Samples) {
    $runs = foreach ($i in 1..$Launches) {
        $options = @('jit', $sample)
        if ($i % 2 -eq 0) { $options += 'reverse' }
        $lines = & dotnet $assembly @options
        if ($LASTEXITCODE -ne 0) { throw "Benchmark failed: $sample`n$($lines -join "`n")" }
        $values = @{}
        foreach ($line in $lines) {
            if ($line -match '^Prepare total=') { $prefix = 'setup' }
            elseif ($line -match '^Explicit delegate preparation=') { $prefix = 'jit' }
            elseif ($line -match '^\w+ (Fast|IL) ') { $prefix = $Matches[1] }
            else { continue }
            foreach ($field in [Regex]::Matches($line, '(\w+)=([0-9.]+)')) {
                $values[$prefix + $field.Groups[1].Value] = [double]::Parse($field.Groups[2].Value, $culture)
            }
        }
        if (!$values.Fastms -or !$values.ILms) { throw "Missing measurements: $sample" }
        [pscustomobject]$values
    }
    $summary = [ordered]@{ Sample = $sample }
    foreach ($field in 'setuptotal','setupindex','setupIL','jitpreparation','FastfirstMs','ILfirstMs',
        'Fastms','ILms','Fastbytes','ILbytes','FastmatchMs','ILmatchMs','Fasttries','ILtries') {
        $summary[$field] = Median $runs.$field
    }
    $gain = $summary.Fastms - $summary.ILms
    $startup = $summary.setuptotal + $summary.jitpreparation + $summary.ILfirstMs - $summary.FastfirstMs
    $summary.Speedup = [Math]::Round($summary.Fastms / $summary.ILms, 2)
    $summary.Wins = @($runs | Where-Object { $_.Fastms -gt $_.ILms }).Count
    $summary.BreakEven = if ($gain -gt 0) { 1 + [Math]::Max(0.0, [Math]::Ceiling($startup / $gain)) } else { 'none' }
    [pscustomobject]$summary | ConvertTo-Json -Compress
}
