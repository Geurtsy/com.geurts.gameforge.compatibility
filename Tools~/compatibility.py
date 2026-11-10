"""Vendor-free bootstrap: exact source admission and fresh private preparation only."""
from __future__ import annotations
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import sys
from datetime import datetime, timezone

PACKAGE_ROOT = Path(__file__).resolve().parents[1]
CATALOGUE = PACKAGE_ROOT / 'Profiles' / 'CompatibilityProfiles.json'


def sha(data):
    return hashlib.sha256(data).hexdigest()


def checked(value):
    path = Path(os.path.abspath(value))
    if len(str(path)) > 259:
        raise ValueError('Path exceeds 259 characters: ' + str(path))
    for entry in (path, *path.parents):
        if entry.is_symlink() or getattr(entry, 'is_junction', lambda: False)():
            raise ValueError('Linked path preserved: ' + str(entry))
    return path


def member(root, relative):
    parts = relative.split('/')
    if not relative or any(part in ('', '.', '..') or '\\' in part or ':' in part or part.rstrip(' .') != part or re.search(r'[<>"|?*\x00-\x1f]', part) or re.fullmatch(r'CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9]', part.split('.')[0], re.I) for part in parts):
        raise ValueError('Unsafe profile/member path: ' + relative)
    path = checked(root.joinpath(*parts))
    if not path.is_relative_to(root):
        raise ValueError('Member escaped source root')
    return path


def decode(raw):
    bom = raw.startswith(b'\xef\xbb\xbf')
    text = raw[3 if bom else 0:].decode('utf-8', errors='strict')
    remainder = text.replace('\r\n', '')
    if sum((bool('\r\n' in text), bool('\n' in remainder), bool('\r' in remainder))) > 1:
        raise ValueError('Mixed newline styles cannot be rewritten safely')
    newline = '\r\n' if '\r\n' in text else '\r' if '\r' in text else '\n'
    return text.replace('\r\n', '\n').replace('\r', '\n'), bom, newline


def substitute(text, pattern, replacement, count):
    expression = re.compile(pattern, re.M)
    matches = list(expression.finditer(text))
    if len(matches) != count:
        raise ValueError(f'Transform expected {count} matches, found {len(matches)}')
    return expression.sub(replacement, text)


def operation(text, op):
    kind, before, after = op['kind'], op.get('before', ''), op.get('after', '')
    count = op.get('expectedMatches', 1)
    if count < 1:
        raise ValueError('Positive match count required')
    esc = re.escape
    if kind == 'steam_runtime_pinvoke':
        from steam_transforms import bindings
        return bindings(text, count)
    if kind == 'steam_runtime_callbacks':
        from steam_transforms import callbacks
        return callbacks(text, count)
    if kind == 'replace':
        if not before:
            raise ValueError('Nonempty public API token required')
        return substitute(text, esc(before), lambda _: after, count)
    if kind == 'guard_api_line':
        return substitute(text, r'^([^\n]*' + esc(before) + r'[^\n]*)$', lambda m: '#if UNITY_6000_6_OR_NEWER\n' + m[0].replace(before, after) + '\n#else\n' + m[0] + '\n#endif', count)
    if kind == 'prepend_unity66_branch':
        return substitute(text, r'^#if UNITY_6000_0_OR_NEWER\n([^\n]*' + esc(before) + r'[^\n]*)$', lambda m: '#if UNITY_6000_6_OR_NEWER\n' + m[1].replace(before, after) + '\n#elif UNITY_6000_0_OR_NEWER\n' + m[1], count)
    if kind == 'development_build_runtime':
        return substitute(text, r'^#if DEVELOPMENT_BUILD\n(?P<development>[^\n]+)\n#elif UNITY_EDITOR\n(?P<editor>[^\n]+)\n#endif$', lambda m: '#if UNITY_EDITOR\n' + m['editor'] + '\n#else\n' + re.match(r'^[ \t]*', m['development'])[0] + 'if (Debug.isDebugBuild) { ' + m['development'].strip() + ' }\n#endif', count)
    if kind == 'loaded_assembly_path':
        return substitute(text, r'^(?P<indent>[ \t]*)string (?P<name>\w+) = (?P<assembly>[\w.\[\]]+)\.Location;\n(?P<nextIndent>[ \t]*)(?P<next>\w+\.ReferencedAssemblies\.Add\((?P=name)\);)$', lambda m: '#if UNITY_6000_6_OR_NEWER\n' + m['indent'] + 'string ' + m['name'] + ' = UnityEngine.AssemblyExtension.GetLoadedAssemblyPath(' + m['assembly'] + ');\n#else\n' + m[0].split('\n')[0] + '\n#endif\n' + m['nextIndent'] + 'if (!string.IsNullOrEmpty(' + m['name'] + ')) ' + m['next'], count)
    if kind == 'assembly_reference_block':
        def references(m):
            indent = m['indent']
            return '#if UNITY_6000_6_OR_NEWER\n' + indent + m['left'] + ' = UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies()\n' + indent + '    .Where(a => !(a is System.Reflection.Emit.AssemblyBuilder))\n' + indent + '    .Select(a => UnityEngine.AssemblyExtension.GetLoadedAssemblyPath(a))\n' + indent + '    .Where(path => !string.IsNullOrEmpty(path))\n' + indent + '    .ToArray();\n#else\n' + m[0] + '\n#endif'
        return substitute(text, r'^(?P<indent>[ \t]*)var (?P<domain>\w+) = System\.AppDomain\.CurrentDomain;\n[ \t]*(?P<left>[\w.]+) = (?P=domain)\n(?:[^\n]*\n)*?[ \t]*\.ToArray\(\);', references, count)
    if kind == 'guard_legacy_fields':
        return substitute(text, r'^(?P<indent>[ \t]*)private static [^\n;]+ ' + esc(before) + r';\n(?:[^\n]*\n)*?[ \t]*private static [^\n;]+ ' + esc(after) + ';', lambda m: m['indent'] + '#if !TEXTCORE_1_0_OR_NEWER\n' + m[0] + '\n' + m['indent'] + '#endif', count)
    if kind == 'remove_unused_struct':
        return substitute(text, r'^[ \t]*private struct ' + esc(before) + r'\n[ \t]*\{\n(?:[ \t]*public [^\n;]+;\n)+[ \t]*\}\n\n', lambda _: '', count)
    if kind == 'runtime_development_guard':
        return substitute(text, r'^#if DEVELOPMENT_BUILD \|\| UNITY_EDITOR\n(?P<indent>[ \t]*)(?P<statement>[^\n]+)\n#endif$', lambda m: m['indent'] + 'if (Application.isEditor || Debug.isDebugBuild)\n' + m['indent'] + '    ' + m['statement'], count)
    if kind in ('field_note', 'field_note_first'):
        occurrence = 0
        def note(m):
            nonlocal occurrence
            occurrence += 1
            return m['indent'] + '// ' + after if kind == 'field_note' or occurrence == 1 else m[0]
        return substitute(text, r'^(?P<indent>[ \t]*)' + esc(before) + '$', note, count)
    raise ValueError('Unknown transform: ' + kind)


def transform(text, profile_file, expected=None):
    for op in profile_file['operations']:
        text = operation(text, op)
    if sha(text.encode('utf-8')) != (expected or profile_file['outputNormalizedHash']):
        raise ValueError('Exact transformed hash mismatch: ' + profile_file['path'])
    return text


def expected_output(entry, digest):
    if digest == entry['outputNormalizedHash'] or any(digest == variant['outputNormalizedHash'] for variant in entry.get('additionalHashVariants', [])):
        return digest
    if digest in entry['inputNormalizedHashes']:
        return entry['outputNormalizedHash']
    for variant in entry.get('additionalHashVariants', []):
        if digest == variant['inputNormalizedHash']:
            return variant['outputNormalizedHash']
    raise ValueError('Unknown source hash; preserved: ' + entry['path'] + ' ' + digest)


def profiles():
    catalogue = json.loads(CATALOGUE.read_text(encoding='utf-8-sig'))
    if catalogue['formatVersion'] != 1:
        raise ValueError('Unknown catalogue format')
    return catalogue['profiles']


def select(profile_id):
    matches = [profile for profile in profiles() if profile['identifier'] == profile_id]
    if len(matches) != 1:
        raise ValueError('Unknown/ambiguous profile identity: ' + profile_id)
    return matches[0]


def inventory(root):
    result = {}
    for folder, directories, files in os.walk(root, followlinks=False):
        directories[:] = sorted(name for name in directories if name != '.git')
        for name in directories + files:
            checked(Path(folder) / name)
        for name in files:
            if name == '.git':
                continue
            path = checked(Path(folder) / name)
            result[path.relative_to(root).as_posix()] = sha(path.read_bytes())
    return dict(sorted(result.items(), key=lambda item: item[0].encode('utf-16-be')))


def fingerprint(items):
    return sha('\n'.join(path + '\0' + digest for path, digest in items.items()).encode('utf-8'))


def validate(profile_id, source_root):
    profile, root = select(profile_id), checked(source_root)
    if not root.is_dir():
        raise ValueError('Select existing source root: ' + str(root))
    marker = member(root, profile['versionMarker']).read_text(encoding='utf-8-sig')
    valid = marker.splitlines()[0].strip() == profile['versionMarkerContains'] if profile['privateLicensedSource'] else profile['versionMarkerContains'] in marker
    if not valid:
        raise ValueError('Version/identity marker mismatch: ' + profile_id)
    complete = True
    seen = set()
    for entry in profile['files']:
        if entry['path'].casefold() in seen:
            raise ValueError('Duplicate profile file')
        seen.add(entry['path'].casefold())
        text, _, _ = decode(member(root, entry['path']).read_bytes())
        digest = sha(text.encode('utf-8'))
        expected = expected_output(entry, digest)
        if digest == expected:
            continue
        complete = False
        transform(text, entry, expected)
    items = inventory(root)
    return dict(profileId=profile_id, admitted=True, alreadyCompatible=complete, sourceFingerprint=fingerprint(items), scope='Exact declared source files only; compilation/native behavior/all dependencies NOT checked', nativeRequirementsChecked=False, requiredNativeTarget=profile.get('requiredNativeTarget') or '', files=len(items))


def reject_installed(root):
    if any(part.casefold() in ('assets', 'library', 'packagecache') for part in root.parts):
        raise ValueError('Prepare requires a private source export, not installed Assets/Library/PackageCache: ' + str(root))


def prepare(profile_id, source_root, destination):
    root, output = checked(source_root), checked(destination)
    reject_installed(root); reject_installed(output)
    if output == root or output.is_relative_to(root) or output == PACKAGE_ROOT or output.is_relative_to(PACKAGE_ROOT):
        raise ValueError('Use separate fresh private output outside input/core repository')
    proof = checked(str(output) + '.GeurtsCompatibilityPreparation.json')
    if output.exists() or proof.exists():
        raise ValueError('Fresh output/proof required; existing bytes preserved')
    admission, profile = validate(profile_id, root), select(profile_id)
    if profile.get('optionalInstalledPackageIdentity') in ('com.unity.render-pipelines.core', 'com.unity.render-pipelines.universal', 'com.unity.shadergraph'):
        raise ValueError('Rendering packages must remain official Unity packages; private preparation is prohibited')
    before, edits = inventory(root), {}
    for relative in before:
        member(output, relative)
    for entry in profile['files']:
        raw = member(root, entry['path']).read_bytes()
        text, bom, newline = decode(raw)
        digest = sha(text.encode('utf-8')); expected = expected_output(entry, digest)
        if digest == expected:
            edits[entry['path']] = raw
        else:
            payload = transform(text, entry, expected).replace('\n', newline).encode('utf-8')
            edits[entry['path']] = (b'\xef\xbb\xbf' if bom else b'') + payload
    output.mkdir(parents=True, exist_ok=False)
    records = []
    for relative, expected in before.items():
        source, target = member(root, relative), member(output, relative)
        if sha(source.read_bytes()) != expected:
            raise ValueError('Source changed after admission; partial output preserved')
        target.parent.mkdir(parents=True, exist_ok=True)
        if relative in edits:
            with target.open('xb') as stream:
                stream.write(edits[relative])
        else:
            with source.open('rb') as incoming, target.open('xb') as outgoing:
                shutil.copyfileobj(incoming, outgoing)
        actual = sha(target.read_bytes())
        if relative not in edits and actual != expected:
            raise ValueError('Unmodified source copy differs')
        records.append(dict(path=relative, inputRawHash=expected, outputRawHash=actual))
    if fingerprint(inventory(root)) != admission['sourceFingerprint']:
        raise ValueError('Source membership/bytes changed; inspect partial private output')
    verified = validate(profile_id, output)
    if not verified['alreadyCompatible']:
        raise ValueError('Prepared output failed exact admission')
    result = dict(formatVersion=1, profileId=profile_id, sourceRoot=str(root), outputRoot=str(output), sourceFingerprint=admission['sourceFingerprint'], preparedUtc=datetime.now(timezone.utc).isoformat(), privateLicensedSource=profile['privateLicensedSource'], compilation='Not checked', nativeRequirementsChecked=False, requiredNativeTarget=profile.get('requiredNativeTarget') or '', files=records)
    with proof.open('x', encoding='utf-8', newline='\n') as stream:
        json.dump(result, stream, indent=2)
    return dict(succeeded=True, outputRoot=str(output), manifestPath=str(proof), scope=verified['scope'], nativeRequirementsChecked=False, requiredNativeTarget=profile.get('requiredNativeTarget') or '')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('action', choices=('profiles', 'validate', 'prepare'))
    parser.add_argument('--profile'); parser.add_argument('--source'); parser.add_argument('--destination')
    args = parser.parse_args()
    try:
        result = profiles() if args.action == 'profiles' else validate(args.profile, args.source) if args.action == 'validate' else prepare(args.profile, args.source, args.destination)
        print(json.dumps(result, indent=2)); return 0
    except Exception as error:
        print(json.dumps(dict(succeeded=False, error=type(error).__name__ + ': ' + str(error), originals='Preserved; a failed fresh preparation can leave partial private output')), file=sys.stderr); return 1


if __name__ == '__main__':
    sys.exit(main())
