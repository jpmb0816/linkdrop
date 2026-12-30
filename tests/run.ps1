$ErrorActionPreference="Stop"
Set-Location "$PSScriptRoot\.."
New-Item -ItemType Directory -Force tests/bin | Out-Null
javac -d tests/bin android/Peer.java tests/Interop.java
if ($LASTEXITCODE) {throw "Java compile failed"}
$env:LINKDROP_TEST_JAVA=(Resolve-Path tests/bin).Path
dotnet run --project windows -c Release -r win-x64 --no-restore -- --test
if ($LASTEXITCODE) {throw "Test failed ($LASTEXITCODE)"}
Write-Output "Receiver tests passed"
