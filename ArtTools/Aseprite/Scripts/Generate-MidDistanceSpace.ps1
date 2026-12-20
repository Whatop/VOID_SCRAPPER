param(
 [string]$ToolRoot=(Split-Path -Parent $PSScriptRoot),
 [ValidatePattern('^[A-Za-z0-9_-]+$')][string]$OutputName='36_MidDistanceSpace',
 [switch]$PreviewOnly
)
$ErrorActionPreference='Stop'
$exe='D:\SteamFolder\steamapps\common\Aseprite\Aseprite.exe'
$utf8=New-Object Text.UTF8Encoding($false,$true)
if(-not(Test-Path -LiteralPath $exe -PathType Leaf)){throw "Missing Aseprite: $exe"}
$outputDir=Join-Path $ToolRoot ('Output\'+$OutputName)
if(-not $PreviewOnly -and (Test-Path -LiteralPath $outputDir)){throw "Output exists; choose a new -OutputName: $outputDir"}
Get-ChildItem -LiteralPath (Join-Path $ToolRoot 'Input') -File -Recurse | ForEach-Object {Write-Output "INPUT: $($_.FullName)"}
$refs=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'mid_distance_space_references.json') -Raw -Encoding UTF8 | ConvertFrom-Json
foreach($ref in $refs){
 if(-not(Test-Path -LiteralPath $ref.Path -PathType Leaf)){throw "Required composition reference missing: $($ref.Path)"}
 if((Get-FileHash -LiteralPath $ref.Path).Hash -ne $ref.SHA256){throw "Reference changed; inspect before rebuilding: $($ref.Path)"}
 Write-Output "CONFIRMED: $($ref.Path)"
}
$protected=@(foreach($folder in @('Input','Output','Scripts')){
 Get-ChildItem -LiteralPath (Join-Path $ToolRoot $folder) -File -Recurse | ForEach-Object {
  [pscustomobject]@{Path=$_.FullName;SHA256=(Get-FileHash -LiteralPath $_.FullName).Hash}
 }
})
$runDir=Join-Path $ToolRoot ('Temp\mid_distance_space_'+(Get-Date -Format 'yyyyMMdd_HHmmss_fff'))
$copies=Join-Path $runDir 'reference_copies';$stage=Join-Path $runDir 'generated'
New-Item -ItemType Directory -Path $copies,$stage -Force | Out-Null
foreach($ref in $refs){Copy-Item -LiteralPath $ref.Path -Destination (Join-Path $copies ([IO.Path]::GetFileName($ref.Path)))}
$lua=Join-Path $PSScriptRoot 'build_mid_distance_space.lua';$bytes=[IO.File]::ReadAllBytes($lua)
if($bytes.Length -ge 3 -and $bytes[0] -eq 239 -and $bytes[1] -eq 187 -and $bytes[2] -eq 191){throw 'Lua must be UTF-8 without BOM.'}
$null=$utf8.GetString($bytes)
$arguments=@('--batch','--script-param',('"sourceDir='+$copies.Replace('\','/')+'"'),'--script-param',('"outputDir='+$stage.Replace('\','/')+'"'),'--script',('"'+$lua+'"'))
$process=Start-Process -FilePath $exe -ArgumentList $arguments -WindowStyle Hidden -Wait -PassThru -RedirectStandardOutput (Join-Path $runDir 'aseprite.stdout.log') -RedirectStandardError (Join-Path $runDir 'aseprite.stderr.log')
$report=Join-Path $stage 'validation.json'
if($process.ExitCode -ne 0 -or -not(Test-Path -LiteralPath $report)){throw "Aseprite build did not validate. Inspect $runDir"}
if(-not((Get-Content -LiteralPath $report -Raw | ConvertFrom-Json).passed)){throw 'Validation failed.'}
foreach($file in $protected){if((Get-FileHash -LiteralPath $file.Path).Hash -ne $file.SHA256){throw "Protected file changed: $($file.Path)"}}
[IO.File]::WriteAllText((Join-Path $stage 'reference_hashes.json'),($refs | ConvertTo-Json -Depth 4),$utf8)
[IO.File]::WriteAllText((Join-Path $stage 'preservation.json'),(@{existingFilesChecked=$protected.Count;changed=0;copiedReferences=$refs.Count}|ConvertTo-Json),$utf8)
if(-not $PreviewOnly){New-Item -ItemType Directory -Path $outputDir | Out-Null;Get-ChildItem -LiteralPath $stage -File | Copy-Item -Destination $outputDir}
Write-Output "VALIDATED_STAGE: $stage"
if(-not $PreviewOnly){Write-Output "PUBLISHED: $outputDir"}
