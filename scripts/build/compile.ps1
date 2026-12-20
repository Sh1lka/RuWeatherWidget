$net = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$wpf = "$net\WPF"
$destWidget = "C:\Antigravity\RuWeatherWidget\RuWeatherWidget"
$refs = @(
    "$wpf\PresentationFramework.dll",
    "$wpf\PresentationCore.dll",
    "$wpf\WindowsBase.dll",
    "$net\System.Xaml.dll",
    "$net\System.Drawing.dll",
    "$net\System.dll",
    "$net\System.Core.dll",
    "$net\System.Device.dll",
    "$destWidget\Microsoft.Web.WebView2.Wpf.dll",
    "$destWidget\Microsoft.Web.WebView2.Core.dll"
)
$refArgs = ($refs | ForEach-Object { "/r:`"$_`"" }) -join " "
$iconResArgs = ""
if (Test-Path "$destWidget\icons") {
    $iconResArgs = (Get-ChildItem "$destWidget\icons\*.png" | ForEach-Object { "/resource:`"$($_.FullName)`",win11_icon_$($_.Name)" }) -join " "
}
Remove-Item "$destWidget\RuWeatherWidget.exe" -ErrorAction SilentlyContinue
$cmd = "& `"$net\csc.exe`" /target:winexe /optimize+ /win32icon:`"$destWidget\app.ico`" /out:`"$destWidget\RuWeatherWidget.exe`" $iconResArgs $refArgs `"$destWidget\Program.cs`""
Invoke-Expression $cmd
if (Test-Path "$destWidget\RuWeatherWidget.exe") {
    Write-Output "Compilation SUCCESS!"
} else {
    Write-Output "Compilation FAILED!"
}
