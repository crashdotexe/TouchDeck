$ErrorActionPreference = 'Stop'
$fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (!(Test-Path -LiteralPath (Join-Path $fx 'csc.exe'))) {
    $fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
}
$compiler = Join-Path $fx 'csc.exe'
$win = Join-Path $env:WINDIR 'System32\WinMetadata'
$out = Join-Path $PSScriptRoot 'TouchDeck-2.2.exe'
$src = Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs' | ForEach-Object { $_.FullName }
if (!(Test-Path -LiteralPath $compiler)) { throw '.NET Framework 4.x C# Compiler wurde nicht gefunden.' }
foreach ($name in @('Windows.Media.winmd','Windows.Foundation.winmd')) {
  if (!(Test-Path -LiteralPath (Join-Path $win $name))) { throw "Windows-Metadaten fehlen: $name" }
}
$resources = @(); foreach ($folder in @("YouTube-Player","YouTube-Connector","YouTube-Player-en","YouTube-Connector-en")) { foreach ($file in (Get-ChildItem (Join-Path $PSScriptRoot $folder) -File)) { $resources += "/resource:$($file.FullName),TouchDeck.Bundle.$folder/$($file.Name)" } }; foreach ($name in @("HILFE.txt","CHANGELOG.txt","README.txt","HELP.en.txt","CHANGELOG.en.txt","README.en.txt")) { $resources += "/resource:$(Join-Path $PSScriptRoot $name),TouchDeck.Bundle.$name" };
$common = @("/nologo","/target:winexe","/platform:anycpu","/optimize+","/codepage:65001","/r:System.Windows.Forms.dll","/r:System.Drawing.dll","/r:System.Management.dll","/r:System.Web.Extensions.dll","/r:$win\Windows.Media.winmd","/r:$win\Windows.Foundation.winmd","/r:$fx\System.Runtime.WindowsRuntime.dll","/r:$fx\System.Runtime.dll")
& $compiler /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Management.dll /r:System.Web.Extensions.dll "/r:$win\Windows.Media.winmd" "/r:$win\Windows.Foundation.winmd" "/r:$fx\System.Runtime.WindowsRuntime.dll" "/r:$fx\System.Runtime.dll" "/out:$out" $resources $src
if ($LASTEXITCODE -ne 0) { throw "Build fehlgeschlagen: $LASTEXITCODE" }
Write-Host "Erstellt: $out"

$tester = Join-Path $PSScriptRoot "TouchDeck-Tester-2.2.exe"
& $compiler $common "/define:TESTER_BUILD" "/out:$tester" $resources $src
if ($LASTEXITCODE -ne 0) { throw "Tester-Build fehlgeschlagen: $LASTEXITCODE" }
Write-Host "Erstellt: $tester"