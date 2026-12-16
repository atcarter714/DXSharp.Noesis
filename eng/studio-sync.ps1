[CmdletBinding()]
param([switch]$Check, [ValidateSet('Debug','Release')][string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$mode = if ($Check) { '--studio-check' } else { '--studio-export' }
dotnet run --project (Join-Path $root 'tests/Verification') -c $Configuration -- $mode $root
if ($LASTEXITCODE -ne 0) { throw "Studio contract operation failed ($LASTEXITCODE)." }
