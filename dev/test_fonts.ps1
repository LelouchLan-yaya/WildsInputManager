$ErrorActionPreference='Stop'
$temp=Join-Path $PSScriptRoot ('fonts-'+[Guid]::NewGuid().ToString('N').Substring(0,8))
New-Item -ItemType Directory -Path $temp | Out-Null
Push-Location -LiteralPath (Join-Path $PSScriptRoot '..\src')
try{
$fw=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$wpf=Join-Path $fw 'WPF'
& "$fw\csc.exe" /nologo /target:exe /main:FontAudit /platform:x64 /optimize+ /codepage:65001 "/out:$temp\WildsInputManager.exe" "/r:$wpf\PresentationCore.dll" "/r:$wpf\PresentationFramework.dll" "/r:$wpf\WindowsBase.dll" /r:System.Xaml.dll /r:System.Web.Extensions.dll /r:System.Core.dll /resource:..\dist\reframework\autorun\WildsInputManager.lua,WildsInputManager.lua /resource:..\dist\reframework\autorun\WildsDirection.lua,WildsDirection.lua /resource:lang.json,lang.json /resource:Moves.json,Moves.json /resource:MovesBeta.json,MovesBeta.json /resource:StageTurns.json,StageTurns.json /r:System.Windows.Forms.dll /resource:Skin.xaml,Skin.xaml /resource:ItemSlot.png,ItemSlot.png /resource:Pad0.png,Pad0.png /resource:Pad1.png,Pad1.png /resource:Pad2.png,Pad2.png /resource:Pad3.png,Pad3.png /resource:Pad4.png,Pad4.png /resource:Pad5.png,Pad5.png /resource:Pad6.png,Pad6.png /resource:Pad7.png,Pad7.png /resource:Pad8.png,Pad8.png /resource:Pad9.png,Pad9.png /win32manifest:app.manifest /resource:Weapons.png,Weapons.png /resource:REFramework01240.gz,REFramework01240.gz /resource:LICENSE-REFramework.txt,LICENSE-REFramework.txt Framework.cs Typography.cs ScoutPointer.cs Glass.cs GameFiles.cs GameHub.cs GameTests.cs Studio.cs PadLayout.cs ControllerHome.cs PadMonitor.cs SteamPad.cs Radial.cs ExtraInputs.cs Diagnostics.cs Categories.cs Controllers.cs PadArt.cs KeyCap.cs Tour.cs Presets.cs Editions.cs Actions.cs LinkedActions.cs Direction.cs Languages.cs Manager.cs Art.cs Library.cs Interface.cs ..\dev\FontAudit.cs
if($LASTEXITCODE){throw "Build failed."}
& "$temp\WildsInputManager.exe" "$temp\results" | Tee-Object -FilePath "$temp\audit.txt"
if($LASTEXITCODE -or (Get-Item "$temp\results\warnings.txt").Length){throw "Check $temp\results\warnings.txt"}
Write-Output $temp
}finally{Pop-Location}
