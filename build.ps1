$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
Push-Location -LiteralPath $PSScriptRoot
try {
    $common = @('/nologo','/codepage:65001','/optimize+','/warn:4','/r:System.Drawing.dll','/r:System.Windows.Forms.dll')
    & $compiler @common /define:ICON_BUILD /out:MakeIcon.exe Badge.cs
    if ($LASTEXITCODE) { throw 'Icon generator failed to compile' }
    & .\MakeIcon.exe MouseGuard.ico
    if ($LASTEXITCODE) { throw 'Icon generation failed' }
    $obj = New-Item -ItemType Directory -Force -Path .\obj
    $data = [System.IO.File]::Create((Join-Path $obj.FullName 'Languages.gz'))
    $zip = [System.IO.Compression.GZipStream]::new($data, [System.IO.Compression.CompressionMode]::Compress)
    $writer = [System.IO.StreamWriter]::new($zip, [System.Text.UTF8Encoding]::new($false))
    try {
        foreach ($locale in (Get-ChildItem -LiteralPath .\Languages -Filter '*.txt' -File | Sort-Object Name)) {
            $writer.WriteLine('[' + $locale.BaseName + ']')
            $writer.WriteLine([System.IO.File]::ReadAllText($locale.FullName))
        }
    }
    finally { $writer.Dispose() }
    $common += '/resource:obj\Languages.gz,Languages.gz'
    $src = @('LanguagePicker.cs','App.cs','Core.cs','Windows.cs','Badge.cs','Dashboard.cs','Words.cs')
    & $compiler @common /resource:LICENSE,LICENSE /win32manifest:MouseGuard.manifest /win32icon:MouseGuard.ico /target:winexe /out:MouseGuard.exe @src
    if ($LASTEXITCODE) { throw 'Application failed to compile' }
    if (-not (Test-Path -LiteralPath .\Tests.cs)) { throw 'Tests.cs is required' }
    & $compiler @common /resource:LICENSE,LICENSE /win32manifest:MouseGuard.manifest /main:MouseGuard.Tests /out:Tests.exe @src Tests.cs
    if ($LASTEXITCODE) { throw 'Tests failed to compile' }
    & .\Tests.exe
    if ($LASTEXITCODE) { throw 'Tests failed' }
}
finally { Pop-Location }
