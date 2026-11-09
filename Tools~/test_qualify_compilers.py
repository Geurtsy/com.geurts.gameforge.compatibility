"""Safety checks for copied-response qualification; no real vendor fixtures."""
from pathlib import Path
import tempfile
import unittest
import qualify_compilers as qualifier

class CompilerQualificationTests(unittest.TestCase):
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

if __name__=='__main__':unittest.main(verbosity=2)
