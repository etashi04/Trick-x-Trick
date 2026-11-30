param([string]$GamePath, [string]$OutputDirectory)
$ErrorActionPreference='Stop'
$source=$PSScriptRoot
if(!$OutputDirectory){$OutputDirectory=Join-Path $source '빌드'}
$OutputDirectory=[IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$compiler=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$icon=Join-Path $source 'InstallerIcon.ico'
$originalIcon=Join-Path $source '원본게임아이콘.ico'
if(!(Test-Path -LiteralPath $icon)){
 if(!$GamePath){throw '아이콘을 최초 생성할 때 원본 게임 경로가 필요합니다.'}
 Add-Type -AssemblyName System.Drawing
 $original=[Drawing.Icon]::ExtractAssociatedIcon((Join-Path $GamePath 'TrickTrick.exe'))
 $stream=[IO.File]::Create($originalIcon)
 try{$original.Save($stream)}finally{$stream.Dispose();$original.Dispose()}
 $iconBuilder=Join-Path $OutputDirectory 'BuildBadgeIcons.dll'
 & $compiler /nologo /target:library /r:System.Drawing.dll "/out:$iconBuilder" (Join-Path $source 'BuildBadgeIcons.cs')
 if($LASTEXITCODE -ne 0){throw '아이콘 생성기 빌드 실패'}
 Add-Type -LiteralPath $iconBuilder
 [BuildBadgeIcons]::Build($originalIcon,$icon)
}
$core=Join-Path $OutputDirectory 'PatchCore.exe'
$refs=@('/r:System.dll','/r:System.Core.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/r:System.IO.Compression.dll','/r:System.IO.Compression.FileSystem.dll')
$coreArgs=@('/nologo','/target:exe','/platform:x64','/optimize+',"/out:$core")+$refs+@("/resource:$(Join-Path $source 'payload.zip'),payload.zip",(Join-Path $source 'PatchCore.cs'),(Join-Path $source 'BuildManifest.cs'))
& $compiler @coreArgs
if($LASTEXITCODE -ne 0){throw '패치 엔진 빌드 실패'}
$configPath=Join-Path $source 'game.json'
$config=Get-Content -LiteralPath $configPath -Raw -Encoding utf8|ConvertFrom-Json
$config.coreHash=(Get-FileHash -LiteralPath $core -Algorithm SHA256).Hash.ToLowerInvariant()
$config|ConvertTo-Json|Set-Content -LiteralPath $configPath -Encoding utf8
$output=Join-Path $OutputDirectory '트릭 × 트릭 한국어 패치 v1.0.0.exe'
$arguments=@('/nologo','/target:winexe','/platform:x64','/optimize+','/main:ModernInstaller',"/out:$output",'/r:System.dll','/r:System.Core.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/r:System.Web.Extensions.dll',"/win32icon:$icon","/resource:$icon,InstallerIcon","/resource:$(Join-Path $source 'InstallerLogo.jpg'),InstallerLogo","/resource:$core,PatchCore","/resource:$configPath,GameConfig","/resource:$(Join-Path $source 'patched-files.tsv'),PatchedFiles",(Join-Path $source 'ModernInstaller.cs'))
& $compiler @arguments
if($LASTEXITCODE -ne 0){throw '자동설치기 빌드 실패'}
$assembly=[Reflection.Assembly]::LoadFile($output)
$resources=@{}
foreach($name in @('InstallerIcon','InstallerLogo','PatchCore','GameConfig','PatchedFiles')){
 $stream=$assembly.GetManifestResourceStream($name);if(!$stream){throw "리소스 누락: $name"}
 $hasher=[Security.Cryptography.SHA256]::Create()
 try{$resources[$name]=[BitConverter]::ToString($hasher.ComputeHash($stream)).Replace('-','').ToLowerInvariant()}finally{$hasher.Dispose();$stream.Dispose()}
}
if($resources.PatchCore -ne $config.coreHash){throw '내장 엔진 불일치'}
@{sha256=(Get-FileHash -LiteralPath $output -Algorithm SHA256).Hash.ToLowerInvariant();resources=$resources;executable=$output;version='v1.0.0'}|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $OutputDirectory 'build-result.json') -Encoding utf8
Write-Output $output
