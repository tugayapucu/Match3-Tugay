# Used by Core CI. Fails unless dotnet comes from one folder and has exactly the approved SDK and runtime.
# With -Trace, also fails unless the three check programs really ran on that runtime.
param(
    [Parameter(Mandatory)] [string] $InstallDir,
    [Parameter(Mandatory)] [string] $Sdk,
    [Parameter(Mandatory)] [string] $Runtime,
    [string] $Trace
)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath($InstallDir)

function Assert-Same($what, $expected, $actual) {
    Write-Host "${what}: $actual"
    if ($actual -ne $expected) { throw "$what should be '$expected' but is '$actual'." }
}

if (-not $Trace) {
    Assert-Same 'dotnet' (Join-Path $root 'dotnet.exe') ([IO.Path]::GetFullPath((Get-Command dotnet).Source))
    Assert-Same 'SDK' $Sdk (dotnet --version)
    # Programs started from their own .exe, such as the test host, look for the runtime here.
    Assert-Same 'DOTNET_ROOT' $root ([IO.Path]::GetFullPath("$env:DOTNET_ROOT"))
    $installed = @(dotnet --list-runtimes)
    $installed | Write-Host
    # .NET uses the newest patch it finds, so a second one could be chosen instead.
    $core = @($installed -like 'Microsoft.NETCore.App *') -join '; '
    Assert-Same 'Runtime' "Microsoft.NETCore.App $Runtime [$(Join-Path $root 'shared\Microsoft.NETCore.App')]" $core
    return
}

# The .NET host writes the program's config file, then the runtime it loads for it.
$expected = Join-Path $root "shared\Microsoft.NETCore.App\$Runtime\coreclr.dll"
$seen = @()
$app = $null
foreach ($line in Get-Content -LiteralPath $Trace) {
    if ($line -match '^Executing as a framework-dependent app as per config file \[(.+)\.runtimeconfig\.json\]') {
        $app = Split-Path $Matches[1] -Leaf
    }
    elseif ($app -and $line -match "^CoreCLR path = '([^']+)'") {
        Assert-Same "$app ran on" $expected ([IO.Path]::GetFullPath($Matches[1]))
        $seen += $app
        $app = $null
    }
}
foreach ($name in 'Match3.Core.EditModeTests', 'AlgorithmChecks', 'BalanceSimulator') {
    if ($seen -notcontains $name) { throw "The trace does not show which runtime $name used." }
}
