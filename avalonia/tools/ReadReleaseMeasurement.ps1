param([Parameter(Mandatory)][string]$RunPath)
$ErrorActionPreference = 'Stop'
$environment = Get-Content -LiteralPath (Join-Path $RunPath 'environment.json') -Raw | ConvertFrom-Json
$rows = Import-Csv -LiteralPath (Join-Path $RunPath 'samples.csv')
$count = if ($environment.Smoke) { 2 } else { 60 }
if ($rows.Count -ne 8 * $count) { throw 'Incomplete measurement. Repeat all states in a fresh session.' }

$states = foreach ($page in 'Clients','Draft') {
    foreach ($cycles in 0,20) {
        foreach ($visible in $true,$false) {
            $group = @($rows | Where-Object {
                $_.Page -eq $page -and $_.Cycles -eq "$cycles" -and $_.Visible -eq "$visible"
            })
            if ($group.Count -ne $count -or ($group.Second -join ',') -ne ((1..$count) -join ',')) {
                throw "Incomplete or duplicate samples in $page, cycles=$cycles, visible=$visible"
            }
            # CPU seconds and elapsed seconds are cumulative within one state.
            $last = $group[-1]
            $cpu = [double]$last.CpuSeconds / [double]$last.Elapsed / [int]$last.Processors
            $result = [ordered]@{
                Page = $page
                Cycles = $cycles
                Visible = $visible
                MeanCpuPercent = [math]::Round(100 * $cpu, 4)
            }
            foreach ($metric in 'WorkingSet','PrivateWorkingSet','PrivateBytes') {
                [long[]]$values = $group.$metric
                [array]::Sort($values)
                $median = ($values[$count/2 - 1] + $values[$count/2]) / 2
                $result["Median" + $metric + "MiB"] = [math]::Round($median / 1MB, 2)
                $result["Peak" + $metric + "MiB"] = [math]::Round($values[-1] / 1MB, 2)
            }
            [pscustomobject]$result
        }
    }
}
[pscustomobject]@{Environment=$environment; SamplesPerState=$count; States=$states} | ConvertTo-Json -Depth 5
