# PowerShell 7, JDK 17, SDK 35 and NDK r28c. Local test signing only.
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$repo = Split-Path $PSScriptRoot
$tools = "$env:ANDROID_HOME/build-tools/35.0.0"
$bin = "$env:ANDROID_NDK_HOME/toolchains/llvm/prebuilt/windows-x86_64/bin"
$target = 'aarch64-linux-android'
$env:CC_aarch64_linux_android = "$bin/aarch64-linux-android26-clang.cmd"
$env:AR_aarch64_linux_android = "$bin/llvm-ar.exe"
$env:CARGO_TARGET_AARCH64_LINUX_ANDROID_LINKER = "$bin/clang.exe"
if (!$env:VF_REMAP_ROOT) { $env:VF_REMAP_ROOT = $repo }
$env:CARGO_TARGET_AARCH64_LINUX_ANDROID_RUSTFLAGS = "-C link-arg=--target=aarch64-linux-android26 -C link-arg=-Wl,-z,max-page-size=16384 --remap-path-prefix=$env:VF_REMAP_ROOT=. --remap-path-prefix=$env:USERPROFILE=profile"
$env:LIBRARY_PATH = "$(rustc --print sysroot)/lib/rustlib/$(rustc -vV | ForEach-Object { if ($_ -match '^host: (.+)') { $Matches[1] } })/lib/self-contained"
$out = "$PSScriptRoot/build/local"
$abi = 'lib/arm64-v8a'
if (!$env:CARGO_TARGET_DIR) { $env:CARGO_TARGET_DIR = "$repo/target" }
$env:PATH = "$env:JAVA_HOME/bin;$env:PATH"
New-Item -Type Directory -Force "$out/$abi" | Out-Null
Push-Location $repo
try {
    cargo build --lib --release --locked --target $target
    Copy-Item "$env:CARGO_TARGET_DIR/$target/release/libviraflecha.so" "$out/$abi/" -Force
    $symbols = & "$bin/llvm-readelf.exe" --dyn-syms --wide "$out/$abi/libviraflecha.so"
    if (!($symbols -match "GLOBAL.*DEFAULT +[0-9]+ +ANativeActivity_onCreate")) {
        throw "NativeActivity entry point missing"
    }
    if (!($symbols -match "GLOBAL.*DEFAULT +[0-9]+ +Java_com_maicondas_viraflecha_GameActivity_back")) { throw "Missing Android back callback" }
    Set-Location $out
    $source = "$PSScriptRoot/src/main"
    (Get-Content "$source/AndroidManifest.xml" -Raw).Replace('<manifest ', '<manifest package="com.maicondas.viraflecha" ') |
        Set-Content AndroidManifest.xml -Encoding utf8NoBOM
    & "$tools/aapt2.exe" compile --dir "$source/res" -o res.zip
    & "$tools/aapt2.exe" link -I "$env:ANDROID_HOME/platforms/android-35/android.jar" --manifest AndroidManifest.xml --min-sdk-version 26 --target-sdk-version 35 --version-code 10 --version-name 0.10-dev -o base.apk res.zip
    $sdk = "$env:ANDROID_HOME/platforms/android-35/android.jar"
    New-Item -Type Directory -Force classes | Out-Null
    javac --release 8 -classpath $sdk -d classes "$source/java/GameActivity.java"
    jar cf bridge.jar -C classes .
    & "$tools/d8.bat" --lib $sdk --min-api 26 --output . bridge.jar
    jar uf0M base.apk classes.dex "$abi/libviraflecha.so"
    & "$tools/zipalign.exe" -f -P 16 4 base.apk aligned.apk
    $keys = "$env:USERPROFILE/.android"
    New-Item -Type Directory -Force $keys | Out-Null
    $key = "$keys/viraflecha-debug.jks"
    if (!(Test-Path $key)) {
        keytool -genkeypair -keystore $key -alias vfdebug -keyalg RSA -keysize 3072 -validity 10000 -storepass android -keypass android -dname "CN=ViraFlecha Debug"
    }
    & "$tools/apksigner.bat" sign --ks $key --ks-pass pass:android --out ViraFlecha.apk aligned.apk
    & "$tools/apksigner.bat" verify --verbose ViraFlecha.apk
    & "$tools/zipalign.exe" -c -P 16 4 ViraFlecha.apk
    Get-FileHash ViraFlecha.apk
} finally {
    Pop-Location
}
