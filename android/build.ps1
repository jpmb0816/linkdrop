param($Sdk=$env:ANDROID_HOME, $ToolsVersion="35.0.1")
$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
function Invoke-BuildStep($exe, [string[]]$parameters) {
    & $exe @parameters
    if ($LASTEXITCODE) { throw "$exe failed" }
}
$jar="$Sdk\platforms\android-35\android.jar"
$tools="$Sdk\build-tools\$ToolsVersion"
$out="$PSScriptRoot\bin"
New-Item -ItemType Directory -Force $out,"$out\classes","$out\dex","$out\src",..\dist | Out-Null
$core="$out\core.jar"
if (!(Test-Path $core)) { Invoke-WebRequest https://repo.maven.apache.org/maven2/com/google/zxing/core/3.5.3/core-3.5.3.jar -OutFile $core -UseBasicParsing }
if ((Get-FileHash $core).Hash -ne '8D8064C1636FDAEF7189DD9055C7D59950A8940A12F2293956446EC3C109FD82') {throw 'Unexpected ZXing digest'}
Invoke-BuildStep "$tools\aapt2.exe" @('compile','--dir','res','-o',"$out\resources.zip")
Invoke-BuildStep "$tools\aapt2.exe" @('link','-I',$jar,'--manifest','AndroidManifest.xml','--java',"$out\src",'-o',"$out\base.apk","$out\resources.zip")
Invoke-BuildStep javac (@('-encoding','UTF-8','-source','8','-target','8','-bootclasspath',"$tools\core-lambda-stubs.jar;$jar",'-classpath',$core,'-d',"$out\classes","$out\src\app\linkdrop\R.java") + (Get-ChildItem *.java).FullName)
Invoke-BuildStep jar @('cf',"$out\app.jar",'-C',"$out\classes",'.')
Invoke-BuildStep "$tools\d8.bat" @('--min-api','28','--lib',$jar,'--output',"$out\dex","$out\app.jar",$core)
Invoke-BuildStep jar @('uf',"$out\base.apk",'-C',"$out\dex",'classes.dex')
Invoke-BuildStep "$tools\zipalign.exe" @('-f','4',"$out\base.apk","$out\aligned.apk")
$key="$PSScriptRoot\debug.jks"
if (!(Test-Path $key)) {
    Invoke-BuildStep keytool @('-genkeypair','-keystore',$key,'-storepass','android','-keypass','android','-alias','debug','-keyalg','RSA','-validity','10000','-dname','CN=Linkdrop Debug')
}
Invoke-BuildStep "$tools\apksigner.bat" @('sign','--ks',$key,'--ks-pass','pass:android','--out','..\dist\Linkdrop.apk',"$out\aligned.apk")
Invoke-BuildStep "$tools\apksigner.bat" @('verify','..\dist\Linkdrop.apk')

