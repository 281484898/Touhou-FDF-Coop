# Requires Windows, .NET Framework 4.x, a matching game installation and the corresponding release ZIP.
param(
 [Parameter(Mandatory=$true)][ValidateRange(1,3)][int]$Part,
 [Parameter(Mandatory=$true)][string]$GameRoot,
 [Parameter(Mandatory=$true)][string]$OutputDirectory
)
$ErrorActionPreference='Stop'
$game=(Get-Item -LiteralPath $GameRoot).FullName
$src=$PSScriptRoot
$repo=Split-Path $src
$ver=@('','1.3.5','0.5.11','0.9.4')[$Part]
$zip=Join-Path $repo "FDF$Part-Coop-$ver.zip"
$fx="$env:WINDIR\Microsoft.NET\Framework\v4.0.30319"
$cc="$fx\csc.exe"
if(!(Test-Path "$game\THMHJ.exe") -or !(Test-Path $cc) -or !(Test-Path $zip)){throw 'Check game path, compiler and release ZIP.'}
if(Test-Path -LiteralPath $OutputDirectory){throw 'Choose a new output directory.'}
$out=(New-Item -Type Directory -Path $OutputDirectory).FullName
$dist="$out\package"
Expand-Archive -LiteralPath $zip -DestinationPath $dist
$name=@('','FestivalPair','SpringPair','NightMod')[$Part]
$mod="$dist\$name"
$arch=if($Part -eq 3){'x64'}else{'x86'}
$prefix="$src\FDF$Part."
$ns=@("/r:$fx\netstandard.dll","/r:$mod\Mono.Cecil.dll")
function Compile-Mod([string]$file,[string]$kind,[string[]]$sources,[string[]]$refs,[string]$platform=$arch){
  [string[]]$paths=foreach($s in $sources){if($s.StartsWith('Shared.')){"$src\$s.cs"}else{"$prefix$s.cs"}}
  & $cc /nologo /codepage:65001 /optimize+ "/platform:$platform" "/target:$kind" "/out:$file" @refs @paths
  if($LASTEXITCODE){throw "Failed to compile $file"}
}
$ref="$out\THMHJ.exe"
if($Part -eq 3){
 Compile-Mod "$mod\CoopBuild.exe" exe @('Build') $ns
 Push-Location -LiteralPath $game
 try{& "$mod\CoopBuild.exe" $ref;if($LASTEXITCODE){throw 'Reference assembly failed'}}finally{Pop-Location}
 Compile-Mod "$mod\Lobby\NightRuntime.dll" library @('Night','OptionalInput','Shared.Meter','Link','Party','Record','Lobby','Paint','Lantern') @("/r:$ref","/r:$game\MonoGame.Framework.dll")
 Compile-Mod "$dist\永夜联机.exe" winexe @('Launcher') @()
 Compile-Mod "$dist\永夜录像.exe" winexe @('Launcher') @('/define:TAPE')
 Compile-Mod "$mod\Peer\Bridge.exe" winexe @('Bridge','Session','Shared.Meter','Shared.Probe','Link') @("/r:$mod\Peer\Steamworks.dll") x86
}else{
 if($Part -eq 1){
    Compile-Mod "$mod\Build.exe" exe @('Build','Base') $ns
    & "$mod\Build.exe" "$game\THMHJ.exe" $ref ref
    if($LASTEXITCODE){throw 'Reference assembly failed'}
    Compile-Mod "$dist\红月联机.exe" winexe @('Boot') @()
 }else{
    Compile-Mod "$mod\Prepare.exe" exe @('Prepare') $ns
    Compile-Mod "$mod\PairBuild.exe" exe @('Build') $ns
    & "$mod\PairBuild.exe" $game ref $ref
    if($LASTEXITCODE){throw 'Reference assembly failed'}
    Compile-Mod "$dist\春雪联机.exe" winexe @('Boot') @()
 }
 $refs=@("/r:$ref","/r:$game\Microsoft.Xna.Framework.dll","/r:$game\Microsoft.Xna.Framework.Graphics.dll","/r:$game\Microsoft.Xna.Framework.Game.dll","/r:$game\Microsoft.Xna.Framework.Xact.dll")
 if($Part -eq 2){Compile-Mod "$mod\Host\SpringWing.dll" library @('Wing','HostLink') $refs}
 Compile-Mod "$mod\PairCore.dll" library @('Fight','Sync','Menu','Combat','Stock','View','Shared.Link','Shared.Controller','Shared.Meter') $refs
 Compile-Mod "$mod\Bridge.exe" exe @('Bridge','Session','Shared.Meter','Shared.Probe','Shared.Link') @("/r:$mod\Steamworks.dll")
}
Write-Output "Mod output: $dist"
