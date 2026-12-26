[CmdletBinding()]
param(
    [ValidateRange(1, 100000)]
    [int]$Runs = 500,

    [int]$Seed = 152,

    [ValidateRange(1, 10)]
    [int]$Difficulty = 1,

    [string]$Deck = 'Standard',

    [string]$Output
)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
if ([string]::IsNullOrWhiteSpace($Output)) {
    $timestamp = Get-Date -Format 'yyyy-MM-dd_HH-mm-ss-fff'
    $Output = Join-Path $PSScriptRoot "Reports/$timestamp"
}

dotnet build (Join-Path $repo 'Deckfinity.csproj') --configuration Debug
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

dotnet run --project (Join-Path $PSScriptRoot 'BalanceAudit.csproj') --configuration Release -- $Runs $Seed $Difficulty $Deck $Output
exit $LASTEXITCODE
