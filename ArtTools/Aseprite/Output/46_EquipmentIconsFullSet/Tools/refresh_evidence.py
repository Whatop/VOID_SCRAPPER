from audit import *
before={f:sha(OUT/f)for f in ['ui-live-layout.json','Evidence/ui-rectangles.json']}
for tool in ['inspect_layout.py','geometry.py']:
 result=subprocess.run([__import__('sys').executable,'-B',str(OUT/'Tools'/tool)],capture_output=True,check=True)
 (OUT/'Evidence'/('refresh-'+tool+'.log')).write_bytes(result.stdout+result.stderr)
after={f:sha(OUT/f)for f in before};assert before==after,'Relevant UI geometry drift; refresh mockups before delivery'
m=json.loads(read(OUT/'manifest.json'));local={r['TextKey']:r for r in csv.DictReader(read(ROOT/'Assets/02_Scripts/Config/Localization/Source/Localization.csv').splitlines())}
for r in m['entries']:
 for fieldname,outfield in [('displayNameKey','localizedName'),('descriptionKey','localizedDescription')]:
  vals={lang:local.get(field(r['rawDefinition'],fieldname),{}).get(lang,'')for lang in ['ko','en']};assert vals==r[outfield],r['id']+' localization drift'
 paths=[r['definition'],r['existingIcon']['path'],r['source'],r['export']]+r.get('additionalMeaningEvidence',[])
 for p in paths:assert (ROOT/p).exists(),p
save('Evidence/final-live-refresh.json',{'relevantSavedUiEvidenceUnchanged':True,'layoutHashes':after,'catalogDefinitionsUnchanged':True,'relevantLocalizedFieldsUnchanged':True,'localizationCSVCurrentSHA256':sha(ROOT/'Assets/02_Scripts/Config/Localization/Source/Localization.csv'),'note':'Concurrent recovery-mission changes observed outside this art pack; no edits or rollback performed. UI node geometry re-read at handoff.'})
print('Current catalog, evidence paths, localized fields and relevant saved UI geometry verified.')
