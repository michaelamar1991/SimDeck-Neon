$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
if (-not (Test-Path -LiteralPath 'Build')) { New-Item -ItemType Directory -Path 'Build' | Out-Null }
$fx='C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$ref=@('Foundation','Storage','Graphics','Media','Globalization') | ForEach-Object {"/reference:C:\Windows\System32\WinMetadata\Windows.$_.winmd"}
& "$fx\csc.exe" /nologo /target:winexe /platform:x64 /optimize /out:Build\SimDeckEvoFovUp.exe "/reference:$fx\System.Runtime.WindowsRuntime.dll" /r:System.Runtime.dll /r:System.Runtime.InteropServices.WindowsRuntime.dll /r:System.Threading.Tasks.dll @ref EvoControl.cs
if ($LASTEXITCODE) {throw 'Compile failed'}
$test=Start-Process -FilePath "$PSScriptRoot\Build\SimDeckEvoFovUp.exe" -ArgumentList '--test' -WindowStyle Hidden -Wait -PassThru -RedirectStandardOutput "$PSScriptRoot\Build\test.txt"
Get-Content Build\test.txt
if ($test.ExitCode) {throw "Test failed $($test.ExitCode)"}
Copy-Item Build\SimDeckEvoFovUp.exe -Destination Build\SimDeckEvoFovDown.exe
Copy-Item Build\SimDeckEvoFovUp.exe -Destination Build\SimDeckEvoPits.exe
} finally { Pop-Location }
