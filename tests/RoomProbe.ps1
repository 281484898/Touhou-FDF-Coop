# Offline regression test. Only the Steam transport and roster are simulated.
$ErrorActionPreference = 'Stop'
$src = Join-Path (Split-Path $PSScriptRoot) 'src'
$cc = "$env:windir\Microsoft.NET\Framework\v4.0.30319\csc.exe"
foreach ($layout in 'Shared','FDF3') {
    $exe = Join-Path ([IO.Path]::GetTempPath()) ("RoomProbe-" + [Guid]::NewGuid().ToString('N') + '.exe')
    try {
        Write-Output "Testing $layout"
        & $cc /nologo /codepage:65001 "/out:$exe" "$src\$layout.Link.cs" "$src\Shared.Meter.cs" "$src\Shared.Probe.cs" "$PSScriptRoot\RoomProbe.cs"
        if ($LASTEXITCODE) { throw 'Could not compile room tests.' }
        & $exe
        if ($LASTEXITCODE) { throw 'Room test failed.' }
    } finally {
        if (Test-Path -LiteralPath $exe) { Remove-Item -LiteralPath $exe }
    }
}
