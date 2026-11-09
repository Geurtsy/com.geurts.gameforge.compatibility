"""Qualify every actual native C# response with unsuppressed copied responses, never editing Unity caches."""
from __future__ import annotations
import argparse
from datetime import datetime, timezone
import json
import os
from pathlib import Path
import re
import subprocess
import sys
import compatibility as core

WARNING = re.compile(r'^[-/](?:nowarn|warn(?:aserror)?)(?:[:+\-]|$)',re.I)
OUTPUT = re.compile(r'^[-/](out|refout|pdb|doc|errorlog|generatedfilesout):',re.I)
INPUT = re.compile(r'^[-/](r|reference|analyzer|additionalfile|additionalfiles|analyzerconfig|embed|addmodule|sourcelink|ruleset):',re.I)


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
        if any(line.startswith('@') for line in lines):
            raise ValueError('Nested response file requires explicit review: '+str(response))
        records.append(dict(path=response,responseFiles=response_files,lines=lines,sources=sources))
    if not records:raise ValueError('No actual native C# responses found. Compile this selected disposable/authorized project normally first.')
    return records


def copied_lines(record, destination):
    result=[]; removed=[]
    for line in record['lines']:
        if WARNING.match(line):removed.append(line);continue
        match=OUTPUT.match(line)
        if match:
            kind=match[1].lower()
            original=line[match.end():].strip()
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


def qualify(project_root, unity_editor, destination, timeout_seconds=1200):
    project=core.checked(project_root);output=core.checked(destination);editor=core.checked(unity_editor)
    core.reject_installed(output)
    if output.exists() or output==project or output.is_relative_to(project) or output==core.PACKAGE_ROOT or output.is_relative_to(core.PACKAGE_ROOT):
        raise ValueError('Use a fresh private evidence folder outside the project/core repository')
    if not editor.is_file() or editor.name.lower()!='unity.exe':raise ValueError('Select the exact assigned installed Unity.exe; no Editor is launched or installed')
    data=editor.parent/'Data';dotnet=data/'DotNetSdk/dotnet.exe';compilers=list((data/'DotNetSdk/sdk').glob('*/Roslyn/bincore/csc.dll'))
    if not dotnet.is_file() or len(compilers)!=1:raise ValueError('Expected one assigned Unity SDK/C# compiler; unsupported SDK layout, no global compiler fallback')
    compiler=compilers[0];records=discover(project);inputs={};results=[]
    def add(path):
        path=core.checked(path if Path(path).is_absolute() else project/path)
        if not path.is_file():raise ValueError('Native input missing: '+str(path))
        if str(path) not in inputs:inputs[str(path)]=core.sha(path.read_bytes())
        return str(path)
    add(dotnet);add(compiler)
    for record in records:
        record['inputPaths']=[add(path) for path in record['responseFiles']]
        for source in record['sources']:record['inputPaths'].append(add(source))
        for line in record['lines']:
            match=INPUT.match(line)
            if match:record['inputPaths'].append(add(argument_path(line[match.end():])))
    output.mkdir(parents=True,exist_ok=False)
    report=dict(formatVersion=1,startedUtc=datetime.now(timezone.utc).isoformat(),project=str(project),unityEditor=str(editor),compiler=str(compiler),scope='Every discovered source-bearing native Csc response, copied outside project/cache; actual native flags are recorded, never changed',nativeResponseCount=len(records),nativeInvocationDefaults=['/noconfig','/nostdlib+'],inputs=inputs,assemblies=results,passed=False,inputsUnchanged=False)
    try:
        for index,record in enumerate(records):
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
            results.append(dict(assembly=record['path'].stem,nativeResponse=str(record['path']),nativeResponseFiles=[str(path) for path in record['responseFiles']],copiedResponse=str(copied),nativeWarningArguments=removed,inputPaths=record['inputPaths'],exitCode=exit_code,diagnosticCount=len(diagnostics)))
        report['inputsUnchanged']=all(Path(path).is_file() and core.sha(Path(path).read_bytes())==digest for path,digest in inputs.items())
        report['passed']=report['inputsUnchanged'] and len(results)==len(records) and all(item['exitCode']==0 and item['diagnosticCount']==0 for item in results)
    finally:
        report['finishedUtc']=datetime.now(timezone.utc).isoformat()
        (output/'qualification.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
    return report


def main():
    parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--project',required=True);parser.add_argument('--unity-editor',required=True);parser.add_argument('--destination',required=True);parser.add_argument('--timeout-seconds',type=int,default=1200);args=parser.parse_args()
    try:
        if args.timeout_seconds<1:raise ValueError('Positive per-assembly timeout required')
        report=qualify(args.project,args.unity_editor,args.destination,args.timeout_seconds)
        print(json.dumps(dict(passed=report['passed'],assemblies=len(report['assemblies']),diagnostics=sum(item['diagnosticCount'] for item in report['assemblies']),inputsUnchanged=report['inputsUnchanged'],evidence=str(Path(args.destination)/'qualification.json'))));return 0 if report['passed'] else 1
    except Exception as error:
        print(json.dumps(dict(passed=False,error=type(error).__name__+': '+str(error),nativeResponses='Never edited')),file=sys.stderr);return 1


if __name__=='__main__':sys.exit(main())
