"""Read-only package metadata, imported asset, documentation and evidence validation."""
from pathlib import Path
import hashlib,json,re
root=Path(__file__).resolve().parents[1]
package=json.loads((root/'package.json').read_text(encoding='utf-8'))
capabilities=json.loads((root/'ForgeCapabilities.json').read_text(encoding='utf-8'))
release=json.loads((root/'ReleaseDocumentation.json').read_text(encoding='utf-8'))
assert package['name']==capabilities['packageId']==release['packageId']=='com.geurts.gameforge.compatibility'
assert package['displayName']=='Geurts Game Forge Compatibility'
assert package['version']==capabilities['packageVersion']==release['packageVersion']=='0.3.0'
assert not any('geurts' in name for name in package.get('dependencies',{})), 'Prerequisite cannot depend on God/peer bricks'
asmdef=json.loads((root/'Editor/Geurts.GameForge.Compatibility.Editor.asmdef').read_text())
assert asmdef['references']==[] and asmdef['precompiledReferences']==[] and asmdef['includePlatforms']==['Editor']
for document in release['currentDocuments']:assert (root/document).is_file(),document
provenance=json.loads((root/'Styles/ThemeProvenance.json').read_text())
assert hashlib.sha256((root/provenance['snapshotPath']).read_bytes()).hexdigest()==provenance['sha256']
for path in root.rglob('*'):
    relative=path.relative_to(root)
    if '.git' in relative.parts or '__pycache__' in relative.parts or not path.is_file():continue
    assert len(str(path))<=259,str(path)
    raw=path.read_bytes()
    if path.suffix.lower() in ('.jpg','.png'):
        assert relative.parts[0]=='Documentation~',str(relative)+': binary exception is limited to documentation evidence'
        assert raw.startswith(b'\xff\xd8') and raw.endswith(b'\xff\xd9') if path.suffix.lower()=='.jpg' else raw.startswith(b'\x89PNG\r\n\x1a\n'),str(relative)+': invalid image evidence'
        continue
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
assert len(catalogue['profiles'])==23
assert sum(len(item['files']) for item in catalogue['profiles'])==184
for profile in catalogue['profiles']:
    assert profile.get('requiredNativeTarget','') in ('','windows_x64'), 'Unknown native target metadata'
    if profile.get('optionalInstalledPackageIdentity'):assert re.fullmatch(r'[a-z0-9]+(?:[._-][a-z0-9]+)*',profile['optionalInstalledPackageIdentity'])
    for member in profile['files']:
        assert re.fullmatch('[a-f0-9]{64}',member['outputNormalizedHash'])
        assert all(re.fullmatch('[a-f0-9]{64}',value) for value in member['inputNormalizedHashes'])
        assert member['operations'] and all(op['expectedMatches']>0 for op in member['operations'])
validation=json.loads((root/'Documentation~/Validation.json').read_text())
for item in validation['evidence']:
    assert hashlib.sha256((root/item['path']).read_bytes()).hexdigest()==item['sha256'],item['path']+': evidence drift'
for item in json.loads((root/'Documentation~/Evidence/OwnSourceCompile.json').read_text())['sourceFiles']:
    assert hashlib.sha256((root/item['path']).read_bytes()).hexdigest()==item['sha256'],item['path']+': source changed after compilation'
print(json.dumps(dict(package=package['name'],version=package['version'],profiles=23,exactFiles=184,sourceChecks='passed')))
