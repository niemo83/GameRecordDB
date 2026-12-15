[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = "High")]
param(
    [string]$ReleaseRoot
)

$ErrorActionPreference = "Stop"

$principal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw "Run this script from an elevated PowerShell session."
}

$projectPath = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))
if ([string]::IsNullOrWhiteSpace($ReleaseRoot)) {
    $workspacePath = Split-Path -Parent $projectPath
    $ReleaseRoot = Join-Path $workspacePath "CollectionManager-releases"
}

$ReleaseRoot = [System.IO.Path]::GetFullPath($ReleaseRoot)
if ($ReleaseRoot.StartsWith(
        $projectPath.TrimEnd('\') + '\',
        [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "ReleaseRoot must be outside the project directory."
}

$deployScript = Join-Path $PSScriptRoot "Configure-IIS.ps1"
if (-not (Test-Path $deployScript)) {
    throw "IIS deployment script not found at '$deployScript'."
}

$releasePath = Join-Path $ReleaseRoot (Get-Date -Format "yyyyMMdd-HHmmss-fff")
if (Test-Path $releasePath) {
    throw "Release directory already exists: '$releasePath'."
}

if (-not $PSCmdlet.ShouldProcess($releasePath, "Publish and deploy the Release build")) {
    return
}

Push-Location $projectPath
try {
    dotnet tool restore
    if ($LASTEXITCODE -ne 0) {
        throw "Restoring local .NET tools failed with exit code $LASTEXITCODE."
    }

    dotnet publish (Join-Path $projectPath "CollectionManager.csproj") -c Release -o $releasePath
    if ($LASTEXITCODE -ne 0) {
        throw "Release publish failed with exit code $LASTEXITCODE."
    }

    & $deployScript -PublishPath $releasePath
}
finally {
    Pop-Location
}
