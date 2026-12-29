# Builds the app. Add -Art to redraw the crow first (needs Python with numpy, scipy and Pillow).
# -Test CrowTest.exe builds the tests instead. -Zip 7.3.0 packs the app that is already built into release\White-Crow-v7.2.0.zip.
param([switch]$Art, [string]$Out = "$PSScriptRoot\..\White Crow\WhiteCrow.exe", [string]$Test, [string]$Zip)
$here = $PSScriptRoot
if ($Zip) {
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $dir = (New-Item -ItemType Directory -Force "$here\..\release").FullName; $file = "$dir\White-Crow-v$Zip.zip"; if (Test-Path $file) { Remove-Item $file }
    $z = [IO.Compression.ZipFile]::Open($file, 'Create')
    foreach ($f in $Out, "$here\..\docs\READ ME.txt", "$here\..\LICENSE") {
        $name = Split-Path $f -Leaf; if ($name -eq 'LICENSE') { $name = 'LICENSE.txt' }
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z, (Resolve-Path $f).Path, "White Crow/$name")
    }
    $z.Dispose(); $file; exit 0
}
if (-not $Test) { [void](New-Item -ItemType Directory -Force (Split-Path $Out)) }
if ($Art) { python "$here\build_sprites.py"; if ($LASTEXITCODE) { exit 1 } }
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
# csc cuts "/resource:" at every comma, so it runs in the sprites folder and gets the bare names. A folder may have a comma in its name.
$res = Get-ChildItem "$here\sprites" -File | ForEach-Object { "/resource:$($_.Name)" }
$Out, $Test = $Out, $Test | ForEach-Object { if ($_) { $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($_) } else { '' } }
$ref = '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll', '/r:System.Core.dll'
Push-Location -LiteralPath "$here\sprites"
if ($Test) { & $csc /nologo /target:exe /optimize+ /main:CrowTest "/out:$Test" $res $ref "$here\WhiteCrow.cs" "$here\CrowTest.cs" }
else { & $csc /nologo /target:winexe /optimize+ "/out:$Out" "/win32icon:$here\sprites\crow.ico" $res $ref "$here\WhiteCrow.cs" }
Pop-Location
exit $LASTEXITCODE
