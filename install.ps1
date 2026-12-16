# Install to the current user's profile, without administrator privileges.
$ErrorActionPreference = 'Stop'
$publish = Join-Path $PSScriptRoot 'dist\release'
dotnet publish (Join-Path $PSScriptRoot 'src\VRAMRun.csproj') -c Release -r win-x64 -p:SelfContained=false -p:PublishSingleFile=true -o $publish
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }

$directory = Join-Path $env:LOCALAPPDATA 'Programs\VRAMRun'
$exe = Join-Path $directory 'VRAMRun.exe'
$link = Join-Path ([Environment]::GetFolderPath('Programs')) 'VRAMRun.lnk'
$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($link)
if ((Test-Path -LiteralPath $link) -and $shortcut.TargetPath -ne $exe) {
    throw "A shortcut to a different app exists at $link."
}
if ((Test-Path -LiteralPath $exe) -and (Get-Item -LiteralPath $exe).VersionInfo.ProductName -ne 'VRAMRun') {
    throw "A different app exists at $exe."
}
New-Item -ItemType Directory -Force -Path $directory | Out-Null
Copy-Item -LiteralPath (Join-Path $publish 'VRAMRun.exe') -Destination $exe
$shortcut.TargetPath = $exe
$shortcut.WorkingDirectory = $directory
$shortcut.IconLocation = "$exe,0"
$shortcut.Save()
Write-Output "Installed: $exe"
Write-Output "Start menu: $link"
