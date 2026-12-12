"""Safety checks for copied-response qualification; no real vendor fixtures."""
from pathlib import Path
import tempfile
import unittest
from unittest import mock
from types import SimpleNamespace
import subprocess
import threading
import qualify_compilers as qualifier

class CompilerQualificationTests(unittest.TestCase):
    def test_input_observation_detects_a_parent_replaced_between_files(self):
        with tempfile.TemporaryDirectory(prefix='gqc-inventory-') as folder:
            root = Path(folder)
            directory = root / 'Inputs'
            directory.mkdir()
            first = directory / 'First.cs'
            second = directory / 'Second.cs'
            for path in (first, second):
                path.write_bytes(b'fixture')
            names = (str(first), str(second))
            self.assertEqual(qualifier.observe_inputs(names), {str(path): qualifier.core.stamp(path) for path in (first, second)})
            read = qualifier.core.no_follow_stat

            def replace_parent(path):
                if path == str(second):
                    directory.rename(root / 'Original')
                    directory.mkdir()
                    second.write_bytes(b'fixture')
                return read(path)

            with mock.patch.object(qualifier.core, 'no_follow_stat', side_effect=replace_parent):
                with self.assertRaisesRegex(ValueError, 'directory changed during observation'):
                    qualifier.observe_inputs(names)

    def compiler_fixture(self, root):
        project=root/'Project';responses=project/'Library/Bee/artifacts/graph';responses.mkdir(parents=True)
        for number in range(4):
            (project/f'Source{number}.cs').write_text(f'class Source{number} {{}}')
            (responses/f'Assembly{number}.rsp').write_text(f'-target:library\n-out:Assembly{number}.dll\n"Source{number}.cs"\n-warn:0\n')
        editor=root/'Editor/Unity.exe';editor.parent.mkdir();editor.write_bytes(b'fixture')
        sdk=editor.parent/'Data/DotNetSdk';sdk.mkdir(parents=True);(sdk/'dotnet.exe').write_bytes(b'fixture')
        compiler=sdk/'sdk/fixture/Roslyn/bincore/csc.dll';compiler.parent.mkdir(parents=True);compiler.write_bytes(b'fixture')
        return project,editor

    def test_parallel_complete_coverage_is_bounded_ordered_and_private(self):
        with tempfile.TemporaryDirectory(prefix='gqc-') as folder:
            root=Path(folder);project,editor=self.compiler_fixture(root)
            barrier=threading.Barrier(2);lock=threading.Lock();active=0;maximum=0;copies=[]
            def compile(command,**options):
                nonlocal active,maximum
                copied=Path(command[-1][1:]);lines=copied.read_text().splitlines()
                self.assertEqual(lines[-2:],['-warn:4','-warnaserror+'])
                self.assertFalse(copied.is_relative_to(project))
                self.assertIn('/noconfig',command);self.assertIn('/nostdlib+',command)
                with lock:active+=1;maximum=max(maximum,active);copies.append(copied)
                barrier.wait(timeout=10)
                with lock:active-=1
                return SimpleNamespace(stdout='',stderr='',returncode=0)
            with mock.patch.object(qualifier.subprocess,'run',side_effect=compile):
                report=qualifier.qualify(project,editor,root/'Private',workers=2)
            self.assertTrue(report['passed']);self.assertEqual(maximum,2)
            self.assertEqual(len(set(copies)),4)
            self.assertEqual([item['assembly'] for item in report['assemblies']],[f'Assembly{i}' for i in range(4)])
            self.assertEqual(report['nativeResponseCount'],4);self.assertEqual(report['parallelWorkers'],2)

    def test_parallel_warning_and_timeout_remain_failures_with_complete_results(self):
        with tempfile.TemporaryDirectory(prefix='gqc-') as folder:
            root=Path(folder);project,editor=self.compiler_fixture(root)
            def compile(command,**options):
                copied=Path(command[-1][1:])
                if 'Assembly1' in str(copied):raise subprocess.TimeoutExpired(command,options['timeout'])
                return SimpleNamespace(stdout='warning CS1030: deliberate control\n' if 'Assembly0' in str(copied) else '',stderr='',returncode=0)
            with mock.patch.object(qualifier.subprocess,'run',side_effect=compile):
                report=qualifier.qualify(project,editor,root/'Private',workers=2)
            self.assertFalse(report['passed']);self.assertEqual(len(report['assemblies']),4)
            self.assertEqual(report['assemblies'][0]['diagnosticCount'],1)
            self.assertEqual(report['assemblies'][1]['exitCode'],-1)
            self.assertTrue(report['inputsUnchanged'])

    def test_parallel_input_race_and_worker_exception_never_produce_pass(self):
        for failure in ('input_race','exception'):
            with self.subTest(failure=failure),tempfile.TemporaryDirectory(prefix='gqc-') as folder:
                root=Path(folder);project,editor=self.compiler_fixture(root);output=root/'Private'
                def compile(command,**options):
                    if 'Assembly0' in command[-1]:
                        if failure=='exception':raise OSError('deliberate compiler launch failure')
                        (project/'Source0.cs').write_text('class ChangedDuringCompilerRun {}')
                    return SimpleNamespace(stdout='',stderr='',returncode=0)
                with mock.patch.object(qualifier.subprocess,'run',side_effect=compile):
                    if failure=='exception':
                        with self.assertRaisesRegex(OSError,'launch failure'):qualifier.qualify(project,editor,output,workers=2)
                    else:
                        report=qualifier.qualify(project,editor,output,workers=2)
                        self.assertFalse(report['passed']);self.assertFalse(report['inputsUnchanged'])
                import json
                self.assertFalse(json.loads((output/'qualification.json').read_text())['passed'])

    def test_removes_every_warning_exception_preserves_compilation_inputs(self):
        original=['-target:library','-define:KEEP_ALL','-r:"Vendor.dll"','-analyzer:"Analyzer.dll"','-additionalfile:"Info.txt"','"Source.cs"','-warn:0','-nowarn:0169,0649','-warnaserror-:CS1701','-out:"Library/Bee/output.dll"','-refout:"Library/Bee/output.ref.dll"','-generatedfilesout:"Library/Bee/generated"']
        lines,removed=qualifier.copied_lines(dict(lines=original),Path('C:/Private/strict'))
        for line in original[:6]:self.assertIn(line,lines)
        self.assertEqual(removed,['-warn:0','-nowarn:0169,0649','-warnaserror-:CS1701'])
        self.assertEqual(lines[-2:],['-warn:4','-warnaserror+'])
        self.assertFalse(any('Library/Bee/' in line for line in lines))
        self.assertTrue(any('generatedfilesout:' in line and 'C:' in line for line in lines))

    def test_discovers_every_native_source_response_and_rejects_nested(self):
        with tempfile.TemporaryDirectory(prefix='ggfc-csc-') as folder:
            project=Path(folder);responses=project/'Library/Bee/artifacts/graph';responses.mkdir(parents=True)
            (responses/'A.rsp').write_text('-target:library\n-out:old.dll\n"A.cs"\n')
            (responses/'B.rsp').write_text('-target:library\n-out:old.dll\n"B.cs"\n')
            (responses/'noncompiler.rsp').write_text('hash=input\n')
            self.assertEqual(len(qualifier.discover(project)),2)
            (responses/'B.rsp').write_text('-target:library\n"B.cs"\n@unreviewed.rsp\n')
            with self.assertRaisesRegex(ValueError,'Nested'):qualifier.discover(project)

    def test_secondary_response_options_and_overrides_are_included(self):
        with tempfile.TemporaryDirectory(prefix='ggfc-csc-') as folder:
            project=Path(folder);responses=project/'Library/Bee/artifacts/graph';responses.mkdir(parents=True)
            (responses/'A.rsp').write_text('-target:library\n-out:old.dll\n"A.cs"\n')
            (responses/'A.rsp2').write_text('-pathmap:original=mapped\n-warn:0\n-nowarn:CS0649\n-out:secondary.dll\n')
            record=qualifier.discover(project)[0]
            self.assertEqual(len(record['responseFiles']),2)
            lines,removed=qualifier.copied_lines(record,Path('C:/Private/strict'))
            self.assertIn('-pathmap:original=mapped',lines)
            self.assertIn('-nowarn:CS0649',removed)
            self.assertTrue(any('secondary.dll' in line and 'C:' in line for line in lines))
            self.assertEqual(lines[-2:],['-warn:4','-warnaserror+'])

    def test_preserves_native_assembly_identity_and_every_output_basename(self):
        record=dict(lines=['-out:"Library/Bee/Foo.Editor.Tests.dll"','-refout:"Library/Bee/Foo.Editor.Tests.ref.dll"','-pdb:"Library/Bee/Foo.Editor.Tests.pdb"','-doc:"Library/Bee/Foo.Editor.Tests.xml"'])
        lines,_=qualifier.copied_lines(record,Path('C:/Private/fresh'))
        for basename in ('Foo.Editor.Tests.dll','Foo.Editor.Tests.ref.dll','Foo.Editor.Tests.pdb','Foo.Editor.Tests.xml'):
            self.assertTrue(any(basename in line and 'C:' in line for line in lines))
        self.assertFalse(any('qualified.dll' in line for line in lines))

    def test_rejects_destination_inside_project_before_writes(self):
        with tempfile.TemporaryDirectory(prefix='ggfc-csc-') as folder:
            project=Path(folder)
            with self.assertRaisesRegex(ValueError,'fresh private'):qualifier.qualify(project,project/'Unity.exe',project/'evidence')
            self.assertFalse((project/'evidence').exists())

    def test_native_ruleset_and_includes_remain_inputs_but_cannot_filter_strict_copy(self):
        # A native explicit None previously concealed real Unity warnings despite warn4/error.
        with tempfile.TemporaryDirectory(prefix='ggfc-policy-') as folder:
            project=Path(folder);child=project/'child.ruleset';native=project/'native.ruleset'
            child.write_text('<RuleSet Name="child" ToolsVersion="16.0"><IncludeAll Action="None" /></RuleSet>')
            native.write_text('<RuleSet Name="native" ToolsVersion="16.0"><Include Path="child.ruleset" Action="Default" /></RuleSet>')
            original={p:p.read_bytes() for p in (native,child)}
            record=dict(project=project,lines=['  -ruleset:"native.ruleset"','-analyzer:"same.dll"','"Same.cs"','  -nowarn:UAC1001','  -out:Native.dll'])
            self.assertEqual(set(qualifier.policy_inputs(record)),{native,child})
            lines,_=qualifier.copied_lines(record,project/'private')
            self.assertFalse(any('ruleset:' in line for line in lines))
            self.assertFalse(any('nowarn:' in line for line in lines))
            self.assertIn('-out:"'+str(project/'private'/'Native.dll')+'"',lines)
            self.assertIn('-analyzer:"same.dll"',lines);self.assertIn('"Same.cs"',lines)
            self.assertEqual(record['diagnosticPolicy'][0]['action'],'removed_ruleset_restore_defaults')
            self.assertEqual(original,{p:p.read_bytes() for p in original})

    def test_global_severity_reset_preserves_generator_options_basename_bom_and_line_endings(self):
        with tempfile.TemporaryDirectory(prefix='ggfc-policy-') as folder:
            project=Path(folder);native=project/'.globalconfig';destination=project/'private'
            raw=b'\xef\xbb\xbfis_global = true\r\nbuild_property.Keep = https://example.test/value:none\r\ndotnet_diagnostic.UAC1001.severity = none\r\ndotnet_analyzer_diagnostic.category-Serialization.severity = silent\r\ncsharp_style_var_for_built_in_types = true:suggestion\r\n'
            native.write_bytes(raw)
            record=dict(project=project,lines=['-analyzerconfig:"'+str(native)+'"','"Same.cs"'])
            lines,_=qualifier.copied_lines(record,destination)
            proof=record['diagnosticPolicy'][0];copied=Path(proof['copiedPath'])
            expected=b'\xef\xbb\xbfis_global = true\r\nbuild_property.Keep = https://example.test/value:none\r\ncsharp_style_var_for_built_in_types = true\r\n'
            self.assertEqual(copied.name,native.name)  # implicit .globalconfig priority remains 100
            self.assertEqual(copied.read_bytes(),expected);self.assertEqual(native.read_bytes(),raw)
            self.assertEqual(len(proof['severityChanges']),3)
            self.assertIn('-analyzerconfig:"'+str(copied)+'"',lines)

    def test_scoped_generator_configuration_stays_at_original_path_and_severity_mixture_fails_closed(self):
        with tempfile.TemporaryDirectory(prefix='ggfc-policy-') as folder:
            project=Path(folder);native=project/'options.editorconfig'
            raw=b'root = true\n[*.cs]\nbuild_property.Keep = SameGeneratorValue\n';native.write_bytes(raw)
            argument='-analyzerconfig:"'+str(native)+'"';record=dict(project=project,lines=[argument,'"Same.cs"'])
            lines,_=qualifier.copied_lines(record,project/'private')
            self.assertIn(argument,lines);self.assertFalse((project/'private').exists())
            for extra in (b'dotnet_diagnostic.UAC1001.severity = none\n',b'csharp_style_var_for_built_in_types = true:silent\n'):
                native.write_bytes(raw+extra)
                with self.assertRaisesRegex(ValueError,'Scoped analyzerconfig'):
                    qualifier.copied_lines(record,project/'private')
                self.assertEqual(native.read_bytes(),raw+extra)

if __name__=='__main__':unittest.main(verbosity=2)
