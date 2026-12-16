$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12
    New-Item -ItemType Directory -Force deps,bin | Out-Null
    function Get-PackageFiles($name,$version,$target,$sha) {
        $zip="deps/$target.zip"
        if (!(Test-Path $zip)) {
            Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/$name/$version/$name.$version.nupkg" -OutFile $zip -UseBasicParsing
        }
        if ((Get-FileHash $zip).Hash -ne $sha) { throw "Invalid checksum for $zip" }
        Expand-Archive $zip "deps/$target" -Force
    }
    Get-PackageFiles naudio 1.10.0 n E4A80EED41DAD794695F9C114432DE4667D20BDFA80825AA94D159708CF29217
    Get-PackageFiles microsoft.windows.sdk.contracts 10.0.19041.1 sdk 7DC674587605F02B0B22266071834DD6E23EFAEED0D615C2A7F1C2601C18698D
    Copy-Item deps/n/lib/net35/NAudio.dll,NAudio-LICENSE.txt bin -Force
    $f="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
    $sdk='deps\sdk\ref\netstandard2.0'
    $refs=@('System.Windows.Forms','System.Drawing','System.Xaml','System.Management','System.Web.Extensions','System.Core','System.Xml') | ForEach-Object {"/r:$_.dll"}
    $refs+=@('System.Runtime.WindowsRuntime.UI.Xaml','WPF\PresentationCore','WPF\PresentationFramework','WPF\WindowsBase','System.Runtime.WindowsRuntime','System.Runtime.InteropServices.WindowsRuntime') | ForEach-Object {"/r:$f\$_.dll"}
    $refs+=@('Windows','Windows.Foundation.UniversalApiContract','Windows.Foundation.FoundationContract') | ForEach-Object {"/r:$sdk\$_.winmd"}
    $runtime=Get-ChildItem "$env:windir\Microsoft.NET\assembly\GAC_MSIL\System.Runtime" -Recurse -Filter System.Runtime.dll | Select-Object -First 1
    & "$f\csc.exe" /nologo /codepage:65001 /target:winexe /out:bin\Pulse.exe /r:bin\NAudio.dll "/r:$($runtime.FullName)" @refs Pulse.cs
    if ($LASTEXITCODE) { throw 'Compilation failed' }
    Compress-Archive bin\Pulse.exe,bin\NAudio.dll,bin\NAudio-LICENSE.txt Pulse-Windows.zip -Force
} finally { Pop-Location }

