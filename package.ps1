param([version]$Version='1.0.0')
$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
$msi="Linkdrop-$Version-x64.msi"
foreach ($file in "dist/$msi",'dist/Linkdrop.apk','extension/manifest.json') {
    if (!(Test-Path $file)) { throw "Missing $file" }
}
# Use Windows tar. GNU tar from Git Bash cannot write ZIP files.
& "$env:SystemRoot\System32\tar.exe" -a -cf dist/Linkdrop.zip README.md SECURITY.md LICENSE inbox.png extension notices -C dist $msi Linkdrop.apk
if ($LASTEXITCODE) {throw "Packaging failed"}
Get-FileHash dist/Linkdrop.zip,dist/Linkdrop.apk
