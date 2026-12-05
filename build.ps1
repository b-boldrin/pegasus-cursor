param(
    [ValidateSet('win-x64', 'win-arm64')]
    [string]$Runtime = 'win-x64',
    [switch]$FrameworkDependent
)

$ErrorActionPreference = 'Stop'

$project = Join-Path $PSScriptRoot 'src\PegasusCursor\PegasusCursor.csproj'
$output = Join-Path $PSScriptRoot 'artifacts'

if (Test-Path $output) {
    Remove-Item $output -Recurse -Force
}

$common = @(
    'publish', $project,
    '-c', 'Release',
    '-r', $Runtime,
    '-o', $output,
    '-p:DebugType=None',
    '-p:DebugSymbols=false'
)

if ($FrameworkDependent) {
    $arguments = $common + @('--self-contained', 'false')
}
else {
    $arguments = $common + @(
        '--self-contained', 'true',
        '-p:PublishSingleFile=true',
        '-p:IncludeNativeLibrariesForSelfExtract=true',
        '-p:EnableCompressionInSingleFile=true'
    )
}

& dotnet @arguments
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish falhou com codigo $LASTEXITCODE"
}

$exe = Join-Path $output 'PegasusCursor.exe'
if (-not (Test-Path $exe)) {
    throw "PegasusCursor.exe nao foi gerado em $output"
}

$size = [Math]::Round((Get-Item $exe).Length / 1MB, 1)
Write-Host "Pronto: $exe ($size MB)"
