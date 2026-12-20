param([switch]$PreviewOnly,[string]$AsepritePath='D:\SteamFolder\steamapps\common\Aseprite\Aseprite.exe')
$ErrorActionPreference='Stop'
$trialRoot=(Split-Path $PSScriptRoot -Parent).Replace('\','/')
$trialOut=$trialRoot+'/Output/43_BaseStationModularTrial'
if(-not(Test-Path -LiteralPath ($trialOut+'/Evidence/preservation_baseline.json'))){throw 'Run the create-only inspection and hash baseline first.'}
if(-not(Test-Path -LiteralPath $AsepritePath)){throw 'Aseprite is missing.'}
if((Test-Path -LiteralPath ($trialOut+'/Sources')) -or (Test-Path -LiteralPath ($trialOut+'/Exports'))){throw 'Create-only runner refuses to overwrite any existing Sources or Exports.'}
$trialScript=$trialRoot+'/Scripts/build_base_station_modular_trial.lua'
$trialBytes=[IO.File]::ReadAllBytes($trialScript)
if($trialBytes.Length -ge 3 -and $trialBytes[0] -eq 239 -and $trialBytes[1] -eq 187 -and $trialBytes[2] -eq 191){throw 'Lua must be UTF-8 without BOM.'}
if($PreviewOnly){Write-Output 'Dry run: 11 modules, PPU32, 2px motifs, 4px geometry. Approved originals remain read-only.';return}
New-Item -ItemType Directory -Path ($trialOut+'/Sources'),($trialOut+'/Exports') | Out-Null
$trialArgs=@('--batch','--script-param',('"outputDir='+$trialOut+'"'),'--script',('"'+$trialScript+'"'))
$trialProcess=Start-Process -FilePath $AsepritePath -ArgumentList $trialArgs -WindowStyle Hidden -Wait -PassThru -RedirectStandardOutput ($trialOut+'/Evidence/generation.stdout.log') -RedirectStandardError ($trialOut+'/Evidence/generation.stderr.log')
if($trialProcess.ExitCode -ne 0 -or -not(Test-Path -LiteralPath ($trialOut+'/asset_manifest.json'))){throw 'Generation failed. Preserve partial outputs and inspect logs.'}
Get-Content -LiteralPath ($trialOut+'/Evidence/generation.stdout.log')
