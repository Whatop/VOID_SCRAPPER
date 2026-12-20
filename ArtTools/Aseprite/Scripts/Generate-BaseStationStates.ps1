param([string]$AsepritePath='D:\SteamFolder\steamapps\common\Aseprite\Aseprite.exe')
$ErrorActionPreference='Stop'
$artRoot=(Split-Path $PSScriptRoot -Parent).Replace('\','/')
$stateOut=$artRoot+'/Output/42_BaseStationStates'
if(-not(Test-Path -LiteralPath ($stateOut+'/Evidence/preservation_baseline.json'))){throw 'Run the read-only audit and hash originals first.'}
if((Test-Path -LiteralPath ($stateOut+'/Sources')) -or (Test-Path -LiteralPath ($stateOut+'/Exports'))){throw 'Create-only generation: existing state assets must not be overwritten.'}
if(-not(Test-Path -LiteralPath $AsepritePath)){throw 'Aseprite is missing.'}
$stateScript=$artRoot+'/Scripts/build_base_station_states.lua'
$stateBytes=[IO.File]::ReadAllBytes($stateScript)
if($stateBytes.Length -ge 3 -and $stateBytes[0] -eq 239 -and $stateBytes[1] -eq 187 -and $stateBytes[2] -eq 191){throw 'Lua must be UTF-8 without BOM.'}
New-Item -ItemType Directory -Path ($stateOut+'/Sources'),($stateOut+'/Exports') | Out-Null
$stateArgs=@('--batch','--script-param',('"artRoot='+$artRoot+'"'),'--script-param',('"outputDir='+$stateOut+'"'),'--script',('"'+$stateScript+'"'))
$stateProc=Start-Process -FilePath $AsepritePath -ArgumentList $stateArgs -WindowStyle Hidden -Wait -PassThru -RedirectStandardOutput ($stateOut+'/Evidence/generation.stdout.log') -RedirectStandardError ($stateOut+'/Evidence/generation.stderr.log')
if($stateProc.ExitCode -ne 0 -or -not(Test-Path -LiteralPath ($stateOut+'/asset_manifest.json'))){throw 'State generation failed; inspect retained logs and partial outputs.'}
Get-Content -LiteralPath ($stateOut+'/Evidence/generation.stdout.log')
