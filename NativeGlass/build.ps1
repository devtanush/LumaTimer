param([string]$Configuration='Release')
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$vswhere=Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$vs=& $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if(!$vs){throw 'Visual Studio C++ build tools required.'}
$msvc=Get-ChildItem (Join-Path $vs 'VC\Tools\MSVC') -Directory | Sort-Object Name -Descending | Select-Object -First 1
$kits=Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10'
$sdk=Get-ChildItem (Join-Path $kits 'Include') -Directory | Where-Object {Test-Path (Join-Path $_.FullName 'cppwinrt\winrt\Windows.UI.Composition.h')} | Sort-Object Name -Descending | Select-Object -First 1
if(!$sdk){throw 'Windows 11 SDK with C++/WinRT headers required.'}
$env:INCLUDE=(@((Join-Path $msvc.FullName 'include'))+(@('ucrt','um','shared','winrt','cppwinrt') | ForEach-Object{Join-Path $sdk.FullName $_})) -join ';'
$env:LIB=(@((Join-Path $msvc.FullName 'lib\x64'))+(@('ucrt\x64','um\x64') | ForEach-Object{Join-Path (Join-Path $kits ('Lib\'+$sdk.Name)) $_})) -join ';'
$bin=Join-Path $msvc.FullName 'bin\Hostx64\x64';$env:PATH="$bin;$env:PATH"
$out=Join-Path $root 'LumaTimer\Native';New-Item $out -ItemType Directory -Force|Out-Null
$build=Join-Path $root 'NativeGlass\obj';New-Item $build -ItemType Directory -Force|Out-Null
Push-Location $build
try{
 & (Join-Path $bin 'cl.exe') /nologo /std:c++20 /EHsc /O2 /MT /LD /DUNICODE /D_UNICODE (Join-Path $PSScriptRoot 'LumaGlass.cpp') /link /OUT:"$out\LumaGlass.dll" /IMPLIB:"$build\LumaGlass.lib" windowsapp.lib runtimeobject.lib CoreMessaging.lib dwmapi.lib user32.lib
 if($LASTEXITCODE -ne 0){throw "C++ build failed: $LASTEXITCODE"}
}finally{Pop-Location}
