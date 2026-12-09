<#
.SYNOPSIS
    Uploads a published ASP.NET Core app to a MonsterASP.NET website over FTPS.

.DESCRIPTION
    The app must be stopped (app_offline.htm) before its DLLs are overwritten, otherwise
    IIS keeps them locked and the transfer fails with "550 ... file in use".

    The script uploads app_offline.htm, waits for the site to go offline, uploads every file
    except web.config, uploads web.config last, removes app_offline.htm and waits for the
    site to answer with the health text again.

.EXAMPLE
    ./deploy/upload.ps1 -SourcePath out/publish -FtpServer site115737.siteasp.net `
        -FtpUser site115737 -FtpPassword '***'
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$SourcePath,

    [Parameter(Mandatory = $true)]
    [string]$FtpServer,

    [Parameter(Mandatory = $true)]
    [string]$FtpUser,

    [Parameter(Mandatory = $true)]
    [string]$FtpPassword,

    # Public URL of the site, used to detect when the app is offline/online again.
    [string]$SiteUrl = 'https://shater.runasp.net',

    # Text returned by GET / when the app is healthy.
    [string]$HealthText = 'Shater API is running',

    # Folder inside the FTP account that maps to the IIS application root.
    [string]$RemoteRoot = '/wwwroot',

    [int]$OfflineTimeoutSeconds = 120,
    [int]$OnlineTimeoutSeconds = 180
)

$ErrorActionPreference = 'Stop'

if (-not (Test-Path $SourcePath)) {
    throw "Publish folder not found: $SourcePath"
}

$SourcePath = (Resolve-Path $SourcePath).Path
$ftpBase = "ftp://$FtpServer"

function Invoke-Curl {
    param([string[]]$Arguments, [string]$What)

    & curl.exe @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "FTP $What failed (curl exit $LASTEXITCODE)."
    }
}

function Upload-File {
    param([string]$FullPath, [string]$RelativePath)

    Invoke-Curl -What "upload of $RelativePath" -Arguments @(
        '-sS', '--ssl-reqd', '--insecure', '--ftp-create-dirs',
        '--max-time', '180',
        '--user', "${FtpUser}:${FtpPassword}",
        '--upload-file', $FullPath,
        "$ftpBase$RemoteRoot/$RelativePath"
    )
}

function Remove-RemoteFile {
    param([string]$RelativePath)

    & curl.exe -sS --ssl-reqd --insecure --max-time 60 `
        --user "${FtpUser}:${FtpPassword}" `
        -Q "DELE $RemoteRoot/$RelativePath" "$ftpBase/" 2>&1 | Out-Null
}

function Get-SiteBody {
    try {
        $response = Invoke-WebRequest -Uri $SiteUrl -UseBasicParsing -TimeoutSec 15
        return [string]$response.Content
    } catch {
        return '<no-response>'
    }
}

function Wait-For {
    param(
        [scriptblock]$Condition,
        [int]$TimeoutSeconds,
        [string]$FailureMessage
    )

    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        if (& $Condition) { return $true }
        Start-Sleep -Seconds 3
    }
    throw $FailureMessage
}

# ---------------------------------------------------------------------------
# 1. Take the site offline so the running app releases its files.
# ---------------------------------------------------------------------------
$offlineFile = Join-Path $env:TEMP 'shater-app_offline.htm'
'<html><body><h1>Deploying a new version...</h1></body></html>' |
    Set-Content $offlineFile -Encoding ascii

Upload-File -FullPath $offlineFile -RelativePath 'app_offline.htm'
Write-Host 'app_offline.htm uploaded'

Wait-For -TimeoutSeconds $OfflineTimeoutSeconds -FailureMessage @'
The site never went offline. Either app_offline.htm is not landing in the application root
or the site URL is wrong. Uploads would hit locked files, so the deploy was aborted.
'@ -Condition {
    (Get-SiteBody) -notmatch [regex]::Escape($HealthText)
} | Out-Null

Write-Host 'site is offline'

# ---------------------------------------------------------------------------
# 2. Upload everything but web.config.
# ---------------------------------------------------------------------------
$files = Get-ChildItem $SourcePath -Recurse -File | Where-Object { $_.Name -ne 'web.config' }
$index = 0

foreach ($file in $files) {
    $index++
    $relative = $file.FullName.Substring($SourcePath.Length + 1).Replace('\', '/')
    Upload-File -FullPath $file.FullName -RelativePath $relative

    if ($index % 20 -eq 0 -or $index -eq $files.Count) {
        Write-Host "uploaded $index/$($files.Count)"
    }
}

# ---------------------------------------------------------------------------
# 3. web.config last, so IIS only switches to the new binaries once they exist.
# ---------------------------------------------------------------------------
$webConfig = Join-Path $SourcePath 'web.config'
if (Test-Path $webConfig) {
    Upload-File -FullPath $webConfig -RelativePath 'web.config'
    Write-Host 'web.config uploaded'
}

# ---------------------------------------------------------------------------
# 4. Bring the site back and verify it.
# ---------------------------------------------------------------------------
Remove-RemoteFile -RelativePath 'app_offline.htm'
Write-Host 'app_offline.htm removed'

Wait-For -TimeoutSeconds $OnlineTimeoutSeconds -FailureMessage @'
The site did not come back after the upload. Check the application logs / Event Viewer
in the hosting panel, then re-run the deployment.
'@ -Condition {
    (Get-SiteBody) -match [regex]::Escape($HealthText)
} | Out-Null

Write-Host "deployment finished: $SiteUrl"
