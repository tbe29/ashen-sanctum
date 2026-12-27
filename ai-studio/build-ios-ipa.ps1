param(
    [string]$Version = "0.1.0",
    [string]$UnityExe = "D:\UnityEditors\6000.3.31f1\Editor\Unity.exe"
)

$ErrorActionPreference = 'Stop'
$root = "d:\game tbe"
$projectPath = Join-Path $root "AshenSanctum"
$xcodeDir = Join-Path $root "build\iOS"
$stageDir = Join-Path $root "build\git-export"
$zipPath = Join-Path $root "build\AshenSanctum-Xcode.zip"
$logPath = Join-Path $root "Logs\ios-export.log"

New-Item -ItemType Directory -Force -Path (Join-Path $root "Logs"), (Join-Path $root "build") | Out-Null
Remove-Item -Recurse -Force $xcodeDir, $stageDir -ErrorAction SilentlyContinue
Remove-Item -Force $zipPath -ErrorAction SilentlyContinue

Write-Host "[1/3] Exporting iOS Xcode project via Unity 6.3 LTS..."
$argsList = @(
    '-batchmode', '-nographics', '-quit',
    '-projectPath', "`"$projectPath`"",
    '-buildTarget', 'iOS',
    '-executeMethod', 'AshenSanctum.Editor.BuildIOS.BuildXcodeProject',
    '-customBuildPath', "`"$xcodeDir`"",
    '-logFile', "`"$logPath`""
)
$proc = Start-Process -FilePath $UnityExe -ArgumentList $argsList -Wait -PassThru
if ($proc.ExitCode -ne 0 -or -not (Test-Path (Join-Path $xcodeDir "Unity-iPhone.xcodeproj"))) {
    Write-Error "Unity iOS export failed (ExitCode=$($proc.ExitCode)). Check $logPath"
    exit 1
}

Write-Host "[2/3] Archiving & splitting Xcode project (45 MB parts)..."
tar -a -c -f $zipPath -C $xcodeDir .
if ($LASTEXITCODE -ne 0) { throw "tar failed with code $LASTEXITCODE" }

New-Item -ItemType Directory -Force -Path "$stageDir\.github\workflows", "$stageDir\xcode-export" | Out-Null
Copy-Item (Join-Path $root ".github\workflows\package-xcode-to-ipa.yml") "$stageDir\.github\workflows\package-xcode-to-ipa.yml" -Force
Set-Content -Path "$stageDir\xcode-export\version.txt" -Value $Version -NoNewline

$chunkSize = 45 * 1024 * 1024
$stream = [System.IO.File]::OpenRead($zipPath)
try {
    $buffer = New-Object byte[] (4 * 1024 * 1024)
    $partNum = 1
    while ($stream.Position -lt $stream.Length) {
        $partPath = Join-Path "$stageDir\xcode-export" ("AshenSanctum-Xcode.zip.{0:D3}" -f $partNum)
        $outStream = [System.IO.File]::Create($partPath)
        try {
            $written = 0
            while ($written -lt $chunkSize -and $stream.Position -lt $stream.Length) {
                $toRead = [Math]::Min($buffer.Length, $chunkSize - $written)
                $read = $stream.Read($buffer, 0, $toRead)
                if ($read -le 0) { break }
                $outStream.Write($buffer, 0, $read)
                $written += $read
            }
        } finally {
            $outStream.Dispose()
        }
        $partNum++
    }
} finally {
    $stream.Dispose()
}

Write-Host "[3/3] Force-pushing ios-xcode-export branch to trigger Cloud Mac IPA build..."
Push-Location $stageDir
try {
    git init -b ios-xcode-export
    git config user.name "Ashen Sanctum Studio"
    git config user.email "ashen-sanctum-studio@users.noreply.github.com"
    git remote add origin https://github.com/tbe29/ashen-sanctum.git
    git add -A
    git commit -m "Export Unity iOS Xcode project v$Version for Cloud Mac IPA build"
    git push -f origin ios-xcode-export
    if ($LASTEXITCODE -ne 0) { throw "git push failed with code $LASTEXITCODE" }
} finally {
    Pop-Location
}

Write-Host "Done! Cloud Mac build triggered at: https://github.com/tbe29/ashen-sanctum/actions/workflows/package-xcode-to-ipa.yml"
