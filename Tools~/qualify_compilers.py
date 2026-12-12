"""Qualify every actual native C# response with unsuppressed copied responses, never editing Unity caches."""
from __future__ import annotations
import argparse
from concurrent.futures import ThreadPoolExecutor
from datetime import datetime, timezone
import json
import os
from pathlib import Path
import re
import stat
import subprocess
import sys
import time
import xml.etree.ElementTree as element_tree
import compatibility as core

WARNING = re.compile(r'^[-/](?:nowarn|warn(?:aserror)?)(?:[:+\-]|$)',re.I)
OUTPUT = re.compile(r'^[-/](out|refout|pdb|doc|errorlog|generatedfilesout):',re.I)
INPUT = re.compile(r'^[-/](r|reference|analyzer|additionalfile|additionalfiles|analyzerconfig|embed|addmodule|sourcelink|ruleset):',re.I)
DIAGNOSTIC_POLICY_VERSION = 'native-default-diagnostics-v1'
POLICY_INPUT = re.compile(r'^[-/](ruleset|analyzerconfig):', re.I)
SEVERITY_KEY = re.compile(r'^(?:dotnet_diagnostic\.[^.]+\.severity|dotnet_analyzer_diagnostic(?:\.category-[^.]+)?\.severity|dotnet_naming_rule\.[^.]+\.severity)$', re.I)
STYLE_KEY = re.compile(r'^(?:dotnet|csharp|visual_basic)_style_', re.I)


def argument_path(value):
    value=value.strip().strip('"')
    if not value or '\x00' in value or '\n' in value or '\r' in value:
        raise ValueError('Unsupported native input argument')
    # Unity native responses use one input path per line. Aliased references are supported.
    if '=' in value and not Path(value).exists():
        value=value.split('=',1)[1].strip('"')
    if ';' in value or '","' in value:
        raise ValueError('Ambiguous multi-path native input must be reviewed explicitly: '+value)
    return value


def discover(project):
    records=[]
    for response in sorted((project/'Library/Bee/artifacts').rglob('*.rsp')):
        response_files=[response]
        secondary=response.with_suffix('.rsp2')
        if secondary.is_file():response_files.append(secondary)
        lines=[line for path in response_files for line in path.read_text(encoding='utf-8-sig').splitlines()]
        sources=[line.strip().strip('"') for line in lines if re.search(r'\.cs"?$',line.strip()) and not line.startswith(('-', '/'))]
        if not sources:continue
        if not any(re.match(r'^[-/](out|target):',line,re.I) for line in lines):
            raise ValueError('Source-bearing response is not recognized as Csc: '+str(response))
        if any(line.strip().startswith('@') for line in lines):
            raise ValueError('Nested response file requires explicit review: '+str(response))
        records.append(dict(project=project,path=response,responseFiles=response_files,lines=lines,sources=sources))
    if not records:raise ValueError('No actual native C# responses found. Compile this selected disposable/authorized project normally first.')
    return records


def policy_path(record, value):
    """Resolve a declared policy input without changing its native location."""
    path=Path(argument_path(value))
    if not path.is_absolute():
        if 'project' not in record:raise ValueError('Relative diagnostic policy requires the actual native project')
        path=record['project']/path
    return core.checked(path)


def policy_inputs(record):
    """Keep original policy inputs and literal ruleset includes observed for concurrent changes too."""
    found=set()
    def include(path):
        if path in found:return
        found.add(path)
        for node in element_tree.fromstring(path.read_bytes()).findall('Include'):
            name=node.get('Path')
            if not name or '%' in name or '$' in name:raise ValueError('Unsupported ruleset include: '+str(path))
            child=Path(name);include(core.checked(child if child.is_absolute() else path.parent/child))
    for line in record['lines']:
        line=line.strip();match=POLICY_INPUT.match(line)
        if not match:continue
        path=policy_path(record,line[match.end():])
        if match[1].lower()=='ruleset':include(path)
        else:found.add(path)
    return sorted(found)


def copied_analyzer_config(native, destination):
    """Remove severity policy only; never relocate scoped generator options."""
    raw=native.read_bytes();text=raw.decode('utf-8-sig');lines=text.splitlines(keepends=True)
    changed=[];kept=[];global_config=native.name.lower()=='.globalconfig';scoped=False
    for line in lines:
        body=line.rstrip('\r\n');ending=line[len(body):]
        if re.match(r'^\s*\[',body):scoped=True
        match=re.match(r'^\s*([^#;\s=]+)\s*=\s*(.*?)\s*$',body)
        if match:
            key,value=match.groups()
            if key.lower()=='is_global':global_config=value.lower()=='true'
            if SEVERITY_KEY.fullmatch(key):changed.append(dict(before=line,after=''));continue
            if STYLE_KEY.match(key):
                suffix=re.search(r':(?:none|silent|suggestion|warning|error)\s*$',value,re.I)
                if suffix:
                    # Retain the style/generator preference; restore its diagnostic's default severity.
                    position=body.rfind(value);replacement=body[:position]+value[:suffix.start()]+ending
                    changed.append(dict(before=line,after=replacement));kept.append(replacement);continue
        kept.append(line)
    if not changed:return None,changed
    if not global_config or scoped:
        raise ValueError('Scoped analyzerconfig severity policy requires explicit scope-preserving support; native input preserved: '+str(native))
    target=core.checked(destination/native.name)
    target.parent.mkdir(parents=True,exist_ok=False)
    result=''.join(kept).encode('utf-8')
    if raw.startswith(b'\xef\xbb\xbf'):result=b'\xef\xbb\xbf'+result
    target.write_bytes(result)
    return target,changed


def copied_lines(record, destination):
    result=[]; removed=[]
    policies=[];record['diagnosticPolicy']=policies
    for line in record['lines']:
        option=line.strip()
        if WARNING.match(option):removed.append(line);continue
        policy=POLICY_INPUT.match(option)
        if policy:
            native=policy_path(record,option[policy.end():]);raw=native.read_bytes()
            proof=dict(kind=policy[1].lower(),nativeArgument=line,nativePath=str(native),nativeStamp=core.stamp(native))
            if policy[1].lower()=='ruleset':
                proof['action']='removed_ruleset_restore_defaults';policies.append(proof);continue
            target,changes=copied_analyzer_config(native,destination/('policy-'+str(len(policies))))
            proof.update(action='copied_global_config_restore_defaults' if target else 'retained_non_diagnostic_config',severityChanges=changes)
            if target:
                proof.update(copiedPath=str(target),copiedStamp=core.stamp(target))
                line='-analyzerconfig:"'+str(target)+'"'
            policies.append(proof);result.append(line);continue
        match=OUTPUT.match(option)
        if match:
            kind=match[1].lower()
            original=option[match.end():].strip()
            quoted=re.fullmatch(r'"([^"]+)"(.*)',original)
            if quoted: original_path,suffix=quoted.group(1),quoted.group(2)
            else:
                parts=original.split(',',1);original_path=parts[0];suffix=','+parts[1] if len(parts)==2 else ''
            basename=Path(original_path).name
            if not basename or basename in ('.','..'):raise ValueError('Unsupported native output basename')
            target=destination/basename
            result.append('-'+kind+':"'+str(target)+'"'+suffix);continue
        result.append(line)
    result.extend(['-warn:4','-warnaserror+'])
    return result,removed


def directory_identity(path):
    observed = core.no_follow_stat(path)
    if not stat.S_ISDIR(observed.st_mode):
        raise NotADirectoryError(path)
    return observed.st_dev, observed.st_ino


def observe_inputs(paths):
    """Check each input and recheck the identities of all parent directories in this pass."""
    directories = {}

    def observe_directory(path):
        if path in directories:
            return
        parent = os.path.dirname(path)
        if parent != path:
            observe_directory(parent)
        directories[path] = directory_identity(path)

    observed = {}
    for path in paths:
        observe_directory(os.path.dirname(path))
        metadata = core.no_follow_stat(path)
        if not stat.S_ISREG(metadata.st_mode):
            raise FileNotFoundError(path)
        observed[path] = core.metadata_stamp(metadata)
    for path, identity in directories.items():
        if directory_identity(path) != identity:
            raise ValueError('Native input directory changed during observation: ' + path)
    return observed


def qualify(project_root, unity_editor, destination, timeout_seconds=1200, workers=None):
    """Compile the complete observed closure in independent private output folders."""
    if workers is not None and (type(workers) is not int or workers < 1):
        raise ValueError('Positive compiler worker count required')
    started=time.monotonic()
    project=core.checked(project_root);output=core.checked(destination);editor=core.checked(unity_editor)
    core.reject_installed(output)
    if output.exists() or output==project or output.is_relative_to(project) or output==core.PACKAGE_ROOT or output.is_relative_to(core.PACKAGE_ROOT):
        raise ValueError('Use a fresh private evidence folder outside the project/core repository')
    if not editor.is_file() or editor.name.lower()!='unity.exe':raise ValueError('Select the exact assigned installed Unity.exe; no Editor is launched or installed')
    data=editor.parent/'Data';dotnet=data/'DotNetSdk/dotnet.exe';compilers=list((data/'DotNetSdk/sdk').glob('*/Roslyn/bincore/csc.dll'))
    if not dotnet.is_file() or len(compilers)!=1:raise ValueError('Expected one assigned Unity SDK/C# compiler; unsupported SDK layout, no global compiler fallback')
    compiler=compilers[0];records=discover(project);paths={};results=[]
    def add(path):
        name = str(core.absolute_path(path if Path(path).is_absolute() else project/path))
        paths[name] = None
        return name
    add(dotnet);add(compiler)
    for record in records:
        record['inputPaths']=[add(path) for path in record['responseFiles']]
        for source in record['sources']:record['inputPaths'].append(add(source))
        for line in record['lines']:
            option=line.strip();match=INPUT.match(option)
            if match:record['inputPaths'].append(add(argument_path(option[match.end():])))
        for path in policy_inputs(record):record['inputPaths'].append(add(path))
    try:
        inputs = observe_inputs(paths)
    except (FileNotFoundError, NotADirectoryError) as error:
        raise ValueError('Native input missing: ' + str(error.filename or error)) from error
    worker_count=min(len(records), workers if workers is not None else max(1,min(4,(os.cpu_count() or 1)//2)))
    inventory_seconds=time.monotonic()-started
    output.mkdir(parents=True,exist_ok=False)
    report=dict(formatVersion=2,inputObservation="file-size-and-mtime; no content-hash validation",diagnosticPolicyVersion=DIAGNOSTIC_POLICY_VERSION,startedUtc=datetime.now(timezone.utc).isoformat(),project=str(project),unityEditor=str(editor),compiler=str(compiler),scope='Every discovered source-bearing native Csc response, default compiler/analyzer diagnostic severity restored only in private copies; actual native flags/policy inputs remain unchanged',nativeResponseCount=len(records),nativeInvocationDefaults=['/noconfig','/nostdlib+'],parallelWorkers=worker_count,inputs=inputs,assemblies=results,passed=False,inputsUnchanged=False,diagnosticPolicyCopiesUnchanged=False)
    try:
        def compile_record(item):
            index,record=item;assembly_started=time.monotonic()
            folder=core.checked(output/(f'{index:04d}-'+record['path'].stem));folder.mkdir()
            lines,removed=copied_lines(record,folder);copied=folder/'qualification.rsp';copied.write_text('\n'.join(lines)+'\n',encoding='utf-8')
            command=[str(dotnet),str(compiler),'/noconfig','/nostdlib+','@'+str(copied)]
            try:
                completed=subprocess.run(command,cwd=project,capture_output=True,text=True,encoding='utf-8',errors='replace',timeout=timeout_seconds,creationflags=subprocess.CREATE_NO_WINDOW if os.name=='nt' else 0)
                log=completed.stdout+completed.stderr;exit_code=completed.returncode
            except subprocess.TimeoutExpired as error:
                log='Compiler timeout: '+str(error);exit_code=-1
            (folder/'compiler.log').write_text(log,encoding='utf-8')
            diagnostics=re.findall(r'(?mi)^.*\b(?:warning|error)\s+[A-Z]+\d+\s*:',log)
            return dict(assembly=record['path'].stem,nativeResponse=str(record['path']),nativeResponseFiles=[str(path) for path in record['responseFiles']],copiedResponse=str(copied),nativeWarningArguments=removed,diagnosticPolicy=record['diagnosticPolicy'],inputPaths=record['inputPaths'],exitCode=exit_code,diagnosticCount=len(diagnostics),durationSeconds=time.monotonic()-assembly_started)
        # Each private compiler reads the same unchanged native references; no job
        # consumes another job's private outputs. map retains native record order.
        with ThreadPoolExecutor(max_workers=worker_count,thread_name_prefix='qualification') as executor:
            results.extend(executor.map(compile_record,enumerate(records)))
        try:
            report['inputsUnchanged'] = observe_inputs(inputs) == inputs
        except (FileNotFoundError, NotADirectoryError):
            report['inputsUnchanged'] = False
        report['diagnosticPolicyCopiesUnchanged']=all(Path(policy['copiedPath']).is_file() and core.stamp(Path(policy['copiedPath']))==policy['copiedStamp'] for record in results for policy in record['diagnosticPolicy'] if 'copiedPath' in policy)
        report['passed']=report['inputsUnchanged'] and report['diagnosticPolicyCopiesUnchanged'] and len(results)==len(records) and all(item['exitCode']==0 and item['diagnosticCount']==0 for item in results)
    finally:
        report['finishedUtc']=datetime.now(timezone.utc).isoformat()
        report['durationSeconds']=time.monotonic()-started
        report['inventorySeconds']=inventory_seconds
        report['compilationSeconds']=report['durationSeconds']-inventory_seconds
        (output/'qualification.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
    return report


def main():
    parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--project',required=True);parser.add_argument('--unity-editor',required=True);parser.add_argument('--destination',required=True);parser.add_argument('--timeout-seconds',type=int,default=1200);parser.add_argument('--workers',type=int,help='Concurrent independent compilers; default uses up to four workers and half the logical CPUs. Use 1 for serial operation.');args=parser.parse_args()
    try:
        if args.timeout_seconds<1:raise ValueError('Positive per-assembly timeout required')
        report=qualify(args.project,args.unity_editor,args.destination,args.timeout_seconds,args.workers)
        print(json.dumps(dict(passed=report['passed'],assemblies=len(report['assemblies']),diagnostics=sum(item['diagnosticCount'] for item in report['assemblies']),inputsUnchanged=report['inputsUnchanged'],evidence=str(Path(args.destination)/'qualification.json'))));return 0 if report['passed'] else 1
    except Exception as error:
        print(json.dumps(dict(passed=False,error=type(error).__name__+': '+str(error),nativeResponses='Never edited')),file=sys.stderr);return 1


if __name__=='__main__':sys.exit(main())
