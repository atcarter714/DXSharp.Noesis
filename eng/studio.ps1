[CmdletBinding()]
param(
    [ValidateSet('OrbitalCommand','Starfighter')][string]$Sample = 'OrbitalCommand',
    [string]$StudioPath = $env:NOESIS_STUDIO_EXE
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$project = Join-Path $root "samples/$Sample/Ui/$Sample.noesis"
if (!(Test-Path -LiteralPath $project -PathType Leaf)) { throw "Studio project not found: $project" }
if (!$StudioPath) {
    foreach ($name in @('NoesisStudio.exe','Studio.exe')) {
        $command = Get-Command $name -CommandType Application -ErrorAction SilentlyContinue
        if ($command) { $StudioPath = $command.Source; break }
    }
}
if (!$StudioPath -or !(Test-Path -LiteralPath $StudioPath -PathType Leaf)) {
    throw 'Specify -StudioPath with the installed Noesis Studio executable, or set NOESIS_STUDIO_EXE.'
}
$exe = (Resolve-Path -LiteralPath $StudioPath).Path
$project = (Resolve-Path -LiteralPath $project).Path
Start-Process -FilePath $exe -ArgumentList ('"' + $project + '"') -WorkingDirectory (Split-Path $project -Parent)
