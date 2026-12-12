"""Vendor-free bootstrap: exact source admission and fresh private preparation only."""
from __future__ import annotations
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import stat
import sys
from datetime import datetime, timezone

PACKAGE_ROOT = Path(__file__).resolve().parents[1]
CATALOGUE = PACKAGE_ROOT / 'Profiles' / 'CompatibilityProfiles.json'


def sha(data):
    return hashlib.sha256(data).hexdigest()


def absolute_path(value):
    path = Path(os.path.abspath(value))
    if len(str(path)) > 259:
        raise ValueError('Path exceeds 259 characters: ' + str(path))
    return path


def no_follow_stat(entry):
    state = os.lstat(entry)
    if stat.S_ISLNK(state.st_mode) or getattr(state, 'st_reparse_tag', 0) == stat.IO_REPARSE_TAG_MOUNT_POINT:
        raise ValueError('Linked path preserved: ' + str(entry))
    return state


def checked(value):
    path = absolute_path(value)
    for entry in (path, *path.parents):
        try:
            no_follow_stat(entry)
        except (FileNotFoundError, NotADirectoryError):
            # Validate the existing ancestors of a prospective output path.
            continue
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


def manifest_value(text,key):
    match=re.search(r'"'+re.escape(key)+r'"\s*:\s*"([^"]*)"',text)
    return match[1] if match else ''


def is_applied(text,op):
    kind=op['kind'];before=op.get('before','');after=op.get('after','')
    if op.get('expectedMatches',0)<1:raise ValueError('A positive expected match count is required')
    if kind=='replace':
        if not before:raise ValueError('A nonempty public-API token is required')
        insertion=len(after)>len(before) and before in after
        prepared=(text if insertion else text.replace(before,'')).count(after) if after else 0
        original=(text.replace(after,'') if insertion else text).count(before)
        if prepared and original:raise ValueError('Mixed original/prepared patch contexts are ambiguous; source was retained')
        if original:return False
        return not after or prepared==op['expectedMatches']
    if kind in ('guard_api_line','prepend_unity66_branch'):return '#if UNITY_6000_6_OR_NEWER' in text and bool(after) and after in text
    if kind=='development_build_runtime':return 'if (Debug.isDebugBuild) {' in text
    if kind=='loaded_assembly_path':return 'AssemblyExtension.GetLoadedAssemblyPath(' in text and 'if (!string.IsNullOrEmpty(' in text
    if kind=='assembly_reference_block':return 'UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies()' in text
    if kind=='guard_legacy_fields':return '#if !TEXTCORE_1_0_OR_NEWER' in text and before in text and after in text
    if kind=='remove_unused_struct':return not re.search(r'\bstruct\s+'+re.escape(before)+r'\b',text)
    if kind=='runtime_development_guard':return 'if (Application.isEditor || Debug.isDebugBuild)' in text
    if kind in ('field_note','field_note_first'):return bool(after) and '// '+after in text
    if kind=='steam_runtime_pinvoke':return 'private static class Native32' in text and 'private static class Native64' in text and 'if (IntPtr.Size == 8)' in text
    if kind=='steam_runtime_callbacks':return 'internal static class MatchmakingCallbackAbi' in text
    return False


def transform(text,profile_file,expected=None):
    if profile_file['path']=='package.json':
        declarations = [op for op in profile_file['operations']
                        if op['kind'] == 'replace' and manifest_value(op.get('after', ''), 'version')]
        if declarations:
            name = manifest_value(text, 'name')
            version = manifest_value(text, 'version')
            prepared = declarations[0]['after']
            if manifest_value(prepared, 'name') and name != manifest_value(prepared, 'name'):
                raise ValueError('Package identity differs from declared patch context')
            if version == manifest_value(prepared, 'version'):
                return text
            matching = [op for op in declarations if version and version == manifest_value(op['before'], 'version')]
            if len(matching) != 1:
                raise ValueError('Package version differs from declared patch context')
            declaration = matching[0]
            original_name = manifest_value(declaration['before'], 'name')
            if original_name and name != original_name:
                raise ValueError('Package identity differs from declared patch context')
            replacement = manifest_value(declaration['after'], 'version')
            return re.sub(r'("version"\s*:\s*")[^"]*(")', lambda m: m[1] + replacement + m[2], text, count=1)
    # Normalize declared prepared stages in memory before replaying the bounded sequence.
    for op in reversed(profile_file['operations']):
        if op['kind']=='replace' and op.get('after') and is_applied(text,op):
            text=text.replace(op['after'],op['before'])
    for op in profile_file['operations']:
        if not is_applied(text,op):text=operation(text,op)
    return text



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
        for name in directories:
            checked(Path(folder) / name)
        for name in files:
            path = checked(Path(folder) / name)
            if name == '.git':
                continue
            result[path.relative_to(root).as_posix()] = stamp(path)
    return dict(sorted(result.items(), key=lambda item: item[0].encode('utf-16-be')))


def metadata_stamp(state):
    return f'{state.st_size}:{state.st_mtime_ns}'


def stamp(path):
    return metadata_stamp(path.stat())


def fingerprint(items):
    # Legacy result member: this is a readable metadata snapshot, never a content digest.
    return '\n'.join(path+'|'+value for path,value in items.items())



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
        output = transform(text, entry)
        if output != text: complete = False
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
    before, edits = inventory(root), {}
    for relative in before:
        member(output, relative)
    for entry in profile['files']:
        raw = member(root, entry['path']).read_bytes()
        text, bom, newline = decode(raw)
        patched_text = transform(text, entry)
        if patched_text != text:
            payload = patched_text.replace('\n', newline).encode('utf-8')
            edits[entry['path']] = (b'\xef\xbb\xbf' if bom else b'') + payload
    output.mkdir(parents=True, exist_ok=False)
    records = []
    for relative, expected in before.items():
        source, target = member(root, relative), member(output, relative)
        if stamp(source) != expected:
            raise ValueError('Source changed after admission; partial output preserved')
        target.parent.mkdir(parents=True, exist_ok=True)
        if relative in edits:
            with target.open('xb') as stream:
                stream.write(edits[relative])
        else:
            with source.open('rb') as incoming, target.open('xb') as outgoing:
                shutil.copyfileobj(incoming, outgoing)
        if relative not in edits: shutil.copystat(source,target)
        actual = stamp(target)
        if relative not in edits and actual != expected:
            raise ValueError('Unmodified source copy differs')
        records.append(dict(path=relative, inputStamp=expected, outputStamp=actual))
    if fingerprint(inventory(root)) != admission['sourceFingerprint']:
        raise ValueError('Source membership/bytes changed; inspect partial private output')
    verified = validate(profile_id, output)
    if not verified['alreadyCompatible']:
        raise ValueError('Prepared output failed exact admission')
    result = dict(formatVersion=2, profileId=profile_id, sourceRoot=str(root), outputRoot=str(output), sourceFingerprint=admission['sourceFingerprint'], preparedUtc=datetime.now(timezone.utc).isoformat(), privateLicensedSource=profile['privateLicensedSource'], compilation='Not checked', nativeRequirementsChecked=False, requiredNativeTarget=profile.get('requiredNativeTarget') or '', files=records)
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
