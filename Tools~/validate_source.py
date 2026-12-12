"""Read-only package metadata, imported asset, documentation and evidence validation."""
from pathlib import Path
import json,re
root=Path(__file__).resolve().parents[1]
package=json.loads((root/'package.json').read_text(encoding='utf-8'))
capabilities=json.loads((root/'ForgeCapabilities.json').read_text(encoding='utf-8'))
release=json.loads((root/'ReleaseDocumentation.json').read_text(encoding='utf-8'))
assert package['name']==capabilities['packageId']==release['packageId']=='com.geurts.gameforge.compatibility'
assert package['displayName']=='Geurts Game Forge Compatibility'
assert package['version']==capabilities['packageVersion']==release['packageVersion']=='0.6.10'
assert not any('geurts' in name for name in package.get('dependencies',{})), 'Prerequisite cannot depend on God/peer bricks'
asmdef=json.loads((root/'Editor/Geurts.GameForge.Compatibility.Editor.asmdef').read_text())
assert asmdef['references']==[] and asmdef['precompiledReferences']==[] and asmdef['includePlatforms']==['Editor']
for document in release['currentDocuments']:assert (root/document).is_file(),document
provenance=json.loads((root/'Styles/ThemeProvenance.json').read_text())
assert (root/provenance['snapshotPath']).is_file(), 'Theme snapshot missing'
for path in root.rglob('*'):
    relative=path.relative_to(root)
    if '.git' in relative.parts or '__pycache__' in relative.parts or not path.is_file():continue
    assert len(str(path))<=259,str(path)
    raw=path.read_bytes()
    if path.suffix.lower() in ('.jpg','.png'):
        assert relative.parts[0]=='Documentation~',str(relative)+': binary exception is limited to documentation evidence'
        assert raw.startswith(b'\xff\xd8') and raw.endswith(b'\xff\xd9') if path.suffix.lower()=='.jpg' else raw.startswith(b'\x89PNG\r\n\x1a\n'),str(relative)+': invalid image evidence'
        continue
    if relative.as_posix() not in release['historicalDocuments']:
        assert b'\n' not in raw.replace(b'\r\n',b''),str(relative)+': LF/mixed authoring'
    text=raw.decode('utf-8')
    if path.suffix=='.cs' and relative.parts[0]=='Editor':
        assert 'IMPORTANT:' in text and '/// <summary>' in text,str(relative)
        assert not re.search(r'using\s+(Sirenix|QFSW|Geurts\.GameForge\.God)',text),str(relative)
    if not any(part.endswith('~') or part.startswith('.') for part in relative.parts) and path.suffix!='.meta' and path.name not in ('.gitattributes','.gitignore'):
        assert Path(str(path)+'.meta').is_file(),str(relative)+': Unity metadata missing'
    if path.suffix=='.md':
        for target in re.findall(r'\]\(([^)]+)\)',text):
            if '://' not in target and not target.startswith('#'):assert (path.parent/target.split('#')[0]).exists(),str(relative)+': '+target
catalogue=json.loads((root/'Profiles/CompatibilityProfiles.json').read_text())
assert len(catalogue['profiles'])==29
assert sum(len(item['files']) for item in catalogue['profiles'])==324
for profile in catalogue['profiles']:
    assert profile.get('requiredNativeTarget','') in ('','windows_x64'), 'Unknown native target metadata'
    if profile.get('optionalInstalledPackageIdentity'):assert re.fullmatch(r'[a-z0-9]+(?:[._-][a-z0-9]+)*',profile['optionalInstalledPackageIdentity'])
    for member in profile['files']:
        assert member['operations'] and all(op['expectedMatches']>0 for op in member['operations'])
validation=json.loads((root/'Documentation~/Validation.json').read_text())
for item in validation['evidence']:
    assert (root/item['path']).is_file(),item['path']+': evidence missing'
for item in json.loads((root/'Documentation~/Evidence/OwnSourceCompile0.3.0.json').read_text())['sourceFiles']:
    assert (root/item['path']).is_file(),item['path']+': compiled source missing'
print(json.dumps(dict(package=package['name'],version=package['version'],profiles=29,exactFiles=324,sourceChecks='passed')))
