param([string]$AsepritePath='D:\SteamFolder\steamapps\common\Aseprite\Aseprite.exe', [string]$OutputDirectory='')
$ErrorActionPreference='Stop'
$artRoot=Split-Path $PSScriptRoot -Parent
$output=if($OutputDirectory){[IO.Path]::GetFullPath($OutputDirectory)}else{Join-Path $artRoot 'Output/41_EquipmentIcons'}
$sourceDir=Join-Path $output 'Sources'
$exportDir=Join-Path $output 'Exports'
if((Test-Path -LiteralPath $sourceDir) -or (Test-Path -LiteralPath $exportDir)){throw 'Create-only production: source/export folder already exists. Preserve it; use a separate reviewed revision.'}
if(-not(Test-Path -LiteralPath $AsepritePath)){throw 'Aseprite executable is missing.'}
$spec=Join-Path $output 'equipment_spec.json'
if(-not(Test-Path -LiteralPath $spec)){throw 'Audited equipment_spec.json must exist before generation.'}
foreach($luaName in @('build_equipment_icons.lua','validate_equipment_icons.lua')) {
 $scriptBytes=[IO.File]::ReadAllBytes((Join-Path $PSScriptRoot $luaName))
 if($scriptBytes.Length -ge 3 -and $scriptBytes[0] -eq 239 -and $scriptBytes[1] -eq 187 -and $scriptBytes[2] -eq 191){throw 'Lua must be UTF-8 without BOM.'}
}
New-Item -ItemType Directory -Path $sourceDir,$exportDir | Out-Null
$scriptPath=Join-Path $PSScriptRoot 'build_equipment_icons.lua'
$asepriteArgs=@('--batch','--script-param',('"outputDir='+$output.Replace('\','/')+'"'),'--script-param',('"specPath='+$spec.Replace('\','/')+'"'),'--script',('"'+$scriptPath.Replace('\','/')+'"'))
$p=Start-Process -FilePath $AsepritePath -ArgumentList $asepriteArgs -WindowStyle Hidden -Wait -PassThru -RedirectStandardOutput (Join-Path $output 'aseprite-generation.stdout.log') -RedirectStandardError (Join-Path $output 'aseprite-generation.stderr.log')
if($p.ExitCode -ne 0){throw 'Aseprite production failed; inspect logs.'}
$validationScript=Join-Path $PSScriptRoot 'validate_equipment_icons.lua'
$validationArgs=@('--batch','--script-param',('"outputDir='+$output.Replace('\','/')+'"'),'--script',('"'+$validationScript.Replace('\','/')+'"'))
$p=Start-Process -FilePath $AsepritePath -ArgumentList $validationArgs -WindowStyle Hidden -Wait -PassThru -RedirectStandardOutput (Join-Path $output 'aseprite-validation.stdout.log') -RedirectStandardError (Join-Path $output 'aseprite-validation.stderr.log')
if($p.ExitCode -ne 0 -or -not(Test-Path -LiteralPath (Join-Path $output 'source_export_validation.json'))){throw 'Aseprite source/export validation did not complete.'}
$validation=Get-Content -LiteralPath (Join-Path $output 'source_export_validation.json') -Raw | ConvertFrom-Json
if(-not $validation.passed){throw 'Source/export validation failed.'}
Write-Output ('Created equipment sources and exports: '+$output)
