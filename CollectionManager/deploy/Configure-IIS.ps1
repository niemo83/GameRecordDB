param(
    [string]$PublishPath = (Join-Path $PSScriptRoot "..\publish"),
    [string]$SiteName = "RecordGameCollection",
    [string]$PoolName = "RecordGameCollectionPool",
    [int]$Port = 8085
)

$ErrorActionPreference = "Stop"

$principal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw "Run this script from an elevated PowerShell session."
}

$PublishPath = [System.IO.Path]::GetFullPath($PublishPath)
$webConfigPath = Join-Path $PublishPath "web.config"
if (-not (Test-Path $webConfigPath)) {
    throw "Published web.config not found at '$webConfigPath'. Publish the app before running this script."
}
if (-not (Test-Path "$env:windir\System32\inetsrv\appcmd.exe")) {
    throw "IIS is not installed. Enable the IIS Web Server role first."
}
if (-not (Test-Path "${env:ProgramFiles}\IIS\Asp.Net Core Module\V2\aspnetcorev2.dll")) {
    throw "The ASP.NET Core IIS Module is missing. Install the .NET 10 Hosting Bundle first."
}

$sqlService = Get-Service -Name "MSSQL`$SQLEXPRESS" -ErrorAction SilentlyContinue
if ($null -eq $sqlService -or $sqlService.Status -ne "Running") {
    throw "SQL Server Express instance SQLEXPRESS is not running."
}

Import-Module WebAdministration

$site = Get-Website -Name $SiteName -ErrorAction SilentlyContinue
if ($null -ne $site) {
    $sitePath = [System.IO.Path]::GetFullPath($site.PhysicalPath)
    $siteBindings = @(Get-WebBinding -Name $SiteName)
    if ($siteBindings.Count -ne 1 -or $siteBindings[0].bindingInformation -ne "127.0.0.1:${Port}:") {
        throw "IIS site '$SiteName' has unexpected bindings. Expected only 127.0.0.1:${Port}:."
    }
}
else {
    $bindingConflict = Get-WebBinding -Protocol "http" -ErrorAction SilentlyContinue |
        Where-Object { $_.bindingInformation -like "*:${Port}:*" }
    if ($null -ne $bindingConflict) {
        throw "HTTP port $Port is already bound in IIS. Choose another port."
    }
}

$pool = Get-Item "IIS:\AppPools\$PoolName" -ErrorAction SilentlyContinue
if ($null -eq $pool) {
    New-WebAppPool -Name $PoolName | Out-Null
}
Set-ItemProperty "IIS:\AppPools\$PoolName" -Name managedRuntimeVersion -Value ""
Set-ItemProperty "IIS:\AppPools\$PoolName" -Name processModel.identityType -Value 4

$connectionString = "Server=localhost\SQLEXPRESS;Database=CollectionManager;Integrated Security=True;MultipleActiveResultSets=true;TrustServerCertificate=True;Connect Timeout=15"
$masterConnectionString = "Server=localhost\SQLEXPRESS;Database=master;Integrated Security=True;TrustServerCertificate=True;Connect Timeout=15"
$masterConnection = New-Object System.Data.SqlClient.SqlConnection
$masterConnection.ConnectionString = $masterConnectionString
$createDatabaseSql = @"
IF DB_ID(N'CollectionManager') IS NULL
    CREATE DATABASE [CollectionManager];
"@

try {
    $masterConnection.Open()
    $command = $masterConnection.CreateCommand()
    $command.CommandText = $createDatabaseSql
    [void]$command.ExecuteNonQuery()
}
finally {
    if ($masterConnection.State -ne [System.Data.ConnectionState]::Closed) {
        $masterConnection.Close()
    }
    $masterConnection.Dispose()
}

$databaseConnection = New-Object System.Data.SqlClient.SqlConnection
$databaseConnection.ConnectionString = $connectionString
try {
    $databaseConnection.Open()
    $command = $databaseConnection.CreateCommand()
    $command.CommandText = @"
SELECT CASE
    WHEN OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL
     AND (
        OBJECT_ID(N'dbo.Consoles', N'U') IS NOT NULL
        OR OBJECT_ID(N'dbo.Games', N'U') IS NOT NULL
        OR OBJECT_ID(N'dbo.Records', N'U') IS NOT NULL
     )
    THEN CAST(1 AS bit)
    ELSE CAST(0 AS bit)
END;
"@
    $legacyDatabase = [bool]$command.ExecuteScalar()
}
finally {
    if ($databaseConnection.State -ne [System.Data.ConnectionState]::Closed) {
        $databaseConnection.Close()
    }
    $databaseConnection.Dispose()
}

if ($legacyDatabase) {
    throw "An existing EnsureCreated database without migration history was found. Back it up and follow the legacy database baseline instructions in the developer guide before deploying."
}

$projectPath = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))
Push-Location $projectPath
dotnet ef database update --connection $connectionString
$migrationExitCode = $LASTEXITCODE
Pop-Location
if ($migrationExitCode -ne 0) {
    throw "EF Core database migration failed with exit code $migrationExitCode."
}

$permissionConnection = New-Object System.Data.SqlClient.SqlConnection
$permissionConnection.ConnectionString = $masterConnectionString
$permissionSql = @"
IF SUSER_ID(N'IIS APPPOOL\$PoolName') IS NULL
    CREATE LOGIN [IIS APPPOOL\$PoolName] FROM WINDOWS;

USE [CollectionManager];

IF USER_ID(N'IIS APPPOOL\$PoolName') IS NULL
    CREATE USER [IIS APPPOOL\$PoolName] FOR LOGIN [IIS APPPOOL\$PoolName];

IF EXISTS (
    SELECT 1
    FROM sys.database_role_members
    WHERE role_principal_id = DATABASE_PRINCIPAL_ID(N'db_owner')
      AND member_principal_id = DATABASE_PRINCIPAL_ID(N'IIS APPPOOL\$PoolName')
)
    ALTER ROLE [db_owner] DROP MEMBER [IIS APPPOOL\$PoolName];

IF NOT EXISTS (
    SELECT 1
    FROM sys.database_role_members
    WHERE role_principal_id = DATABASE_PRINCIPAL_ID(N'db_datareader')
      AND member_principal_id = DATABASE_PRINCIPAL_ID(N'IIS APPPOOL\$PoolName')
)
    ALTER ROLE [db_datareader] ADD MEMBER [IIS APPPOOL\$PoolName];

IF NOT EXISTS (
    SELECT 1
    FROM sys.database_role_members
    WHERE role_principal_id = DATABASE_PRINCIPAL_ID(N'db_datawriter')
      AND member_principal_id = DATABASE_PRINCIPAL_ID(N'IIS APPPOOL\$PoolName')
)
    ALTER ROLE [db_datawriter] ADD MEMBER [IIS APPPOOL\$PoolName];
"@
try {
    $permissionConnection.Open()
    $command = $permissionConnection.CreateCommand()
    $command.CommandText = $permissionSql
    [void]$command.ExecuteNonQuery()
}
finally {
    if ($permissionConnection.State -ne [System.Data.ConnectionState]::Closed) {
        $permissionConnection.Close()
    }
    $permissionConnection.Dispose()
}

$xml = New-Object System.Xml.XmlDocument
$xml.PreserveWhitespace = $true
$xml.Load($webConfigPath)
$aspNetCore = $xml.SelectSingleNode("/configuration/location/system.webServer/aspNetCore")
if ($null -eq $aspNetCore) {
    throw "The published web.config does not contain an ASP.NET Core handler."
}

$environmentVariables = $aspNetCore.SelectSingleNode("environmentVariables")
if ($null -eq $environmentVariables) {
    $environmentVariables = $xml.CreateElement("environmentVariables")
    [void]$aspNetCore.AppendChild($environmentVariables)
}

$connectionVariable = $environmentVariables.SelectSingleNode("environmentVariable[@name='ConnectionStrings__DefaultConnection']")
if ($null -eq $connectionVariable) {
    $connectionVariable = $xml.CreateElement("environmentVariable")
    [void]$environmentVariables.AppendChild($connectionVariable)
}
$connectionVariable.SetAttribute("name", "ConnectionStrings__DefaultConnection")
$connectionVariable.SetAttribute("value", $connectionString)
$xml.Save($webConfigPath)

$aclOutput = & icacls.exe $PublishPath /grant "IIS AppPool\${PoolName}:(OI)(CI)(RX)" /T
if ($LASTEXITCODE -ne 0) {
    throw "Could not grant the application pool read access to '$PublishPath'. $aclOutput"
}

if ($null -eq $site) {
    New-Website -Name $SiteName -PhysicalPath $PublishPath -IPAddress "127.0.0.1" -Port $Port -ApplicationPool $PoolName | Out-Null
}
elseif ($sitePath -ne $PublishPath) {
    if ($site.State -eq "Started") {
        Stop-Website -Name $SiteName
    }

    Set-ItemProperty "IIS:\Sites\$SiteName" -Name physicalPath -Value $PublishPath
}

Start-WebAppPool -Name $PoolName
Start-Website -Name $SiteName

$url = "http://127.0.0.1:$Port/"
$response = Invoke-WebRequest -Uri $url -UseBasicParsing -TimeoutSec 60
if ($response.StatusCode -ne 200 -or $response.Content -notmatch "Video games") {
    throw "The IIS smoke test did not return the expected Games page. URL: $url; HTTP status: $($response.StatusCode)"
}

Write-Output "IIS deployment succeeded: $url"
Write-Output "Site: $SiteName; app pool: $PoolName; SQL database: CollectionManager"
