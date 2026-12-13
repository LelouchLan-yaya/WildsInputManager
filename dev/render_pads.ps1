$ErrorActionPreference='Stop'
Push-Location -LiteralPath (Join-Path $PSScriptRoot '..')
try{
    $fw=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $wpf=Join-Path $fw 'WPF'
    & "$fw\csc.exe" /nologo /target:exe /optimize+ /codepage:65001 /out:dev\RenderPads.exe "/r:$wpf\PresentationCore.dll" "/r:$wpf\WindowsBase.dll" /r:System.Xaml.dll src\PadLayout.cs dev\RenderPads.cs
    if($LASTEXITCODE){throw "Build failed"}
    & .\dev\RenderPads.exe
    if($LASTEXITCODE){throw "Render failed"}
}finally{Pop-Location}
