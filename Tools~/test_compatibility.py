"""Independent host safety tests; fixtures are authored here, never vendor source."""
import importlib.util
import json
from pathlib import Path
import tempfile
import unittest

spec=importlib.util.spec_from_file_location('compatibility',Path(__file__).with_name('compatibility.py'))
core=importlib.util.module_from_spec(spec);spec.loader.exec_module(core)


class PreparationSafetyTests(unittest.TestCase):
    def test_rendering_preparation_keeps_exact_source_admission(self):
        for identity in ('com.unity.render-pipelines.core', 'com.unity.render-pipelines.universal', 'com.unity.shadergraph'):
            self.profile['optionalInstalledPackageIdentity']=identity
            destination=self.root/identity
            original=core.inventory(self.source)
            result=core.prepare('authored_test',self.source,destination)
            self.assertEqual(original,core.inventory(self.source))
            self.assertTrue((destination/'owned.cs').exists())
            (self.source/'owned.cs').write_bytes(b'unknown modified source')
            with self.assertRaisesRegex(ValueError,'expected 1'):
                core.prepare('authored_test',self.source,self.root/'refused')
            self.assertFalse((self.root/'refused').exists())
            (self.source/'owned.cs').write_bytes(self.raw)

    def test_mixed_patch_contexts_cannot_be_admitted_as_prepared(self):
        (self.source/'owned.cs').write_text('API_OLD\nAPI_NEW\n')
        with self.assertRaisesRegex(ValueError,'Mixed original/prepared'):
            core.prepare('authored_test',self.source,self.root/'mixed')
        self.assertFalse((self.root/'mixed').exists())

    def test_overlapping_contexts_prepare_and_repeat_without_hashes(self):
        for before,after in [('OLD_KEEP','KEEP'),('KEEP','NEW_KEEP')]:
            entry=dict(path='owned.cs',operations=[dict(kind='replace',before=before,after=after,expectedMatches=1)])
            self.assertEqual(core.transform(before,entry),after)
            self.assertEqual(core.transform(after,entry),after)

    def test_sequential_replacement_contexts_remain_idempotent(self):
        entry=dict(path='owned.cs',operations=[dict(kind='replace',before='OLD',after='MID',expectedMatches=1),dict(kind='replace',before='MID',after='NEW',expectedMatches=1)])
        self.assertEqual(core.transform('OLD',entry),'NEW')
        self.assertEqual(core.transform('NEW',entry),'NEW')

    def test_manifest_admits_only_declared_upstream_and_previous_prepared_versions(self):
        versions = ('1.0.0', '1.0.1-prepared.1')
        output = '1.0.2-prepared.1'
        entry = dict(path='package.json', operations=[
            dict(kind='replace', before=f'"version": "{version}"',
                 after=f'"version": "{output}"', expectedMatches=1)
            for version in versions
        ])
        def manifest(version):
            return f'{{"name": "example", "version": "{version}", "author": "Retained"}}'

        for version in (*versions, output):
            self.assertEqual(core.transform(manifest(version), entry), manifest(output))
        with self.assertRaisesRegex(ValueError, 'Package version differs'):
            core.transform(manifest('1.0.1'), entry)

    def test_reviewed_optional_field_removals_replay_with_other_blank_lines(self):
        profiles = {profile['identifier']: profile for profile in self.original()}
        members = (
            ('2d_psdimporter_15_0_1_unity66', 'Editor/PSDPlugin/PsdFile/PsdFile.cs', 'ELoadFlag m_LoadFlag'),
            ('2d_tilemap_1_0_0_unity66', 'Editor/GridEditorUtility.cs', 'private static Material s_Material'),
            ('2d_tilemap_1_0_0_unity66', 'Editor/TileSet/TileSetImporterEditor.cs', 'private Editor m_SpriteAtlasEditor'),
            ('2d_tilemap_1_0_0_unity66', 'Editor/UI/SceneViewTilemapFocusOverlay.cs', 'readonly TextElement m_Label'),
            ('2d_tilemap_1_0_0_unity66', 'Editor/UI/TilePaletteBrushInspectorPopup.cs', 'private BaseField<bool> trigger'),
        )
        for identity, path, field in members:
            with self.subTest(path=path):
                entry = next(member for member in profiles[identity]['files'] if member['path'] == path)
                operation = next(item for item in entry['operations'] if field in item['before'])
                recipe = dict(path=path, operations=[operation])
                extras = 'Unrelated code.\n\nMore unrelated code.\n\n'
                original = extras + operation['before']
                prepared = extras + operation['after']
                self.assertEqual(core.transform(original, recipe), prepared)
                self.assertEqual(core.transform(prepared, recipe), prepared)
                with self.assertRaisesRegex(ValueError, 'expected 1'):
                    core.transform(extras, recipe)

    def test_maintained_fishnet_identity_requires_retained_code_contexts(self):
        profile = next(item for item in self.original() if item['identifier'] == 'fishnet_5_0_1_dreadvault_1')
        self.assertEqual(profile['sourceVersion'], profile['outputVersion'])
        for entry in profile['files']:
            with self.subTest(path=entry['path']):
                context = entry['operations'][0]['after']
                if entry['path'] == 'package.json':
                    self.assertEqual(core.transform(context, entry), context)
                    with self.assertRaisesRegex(ValueError, 'Package version differs'):
                        core.transform(context.replace('5.0.1-dreadvault.1', '5.0.2-dreadvault.1'), entry)
                else:
                    self.assertEqual(core.transform(context, entry), context)
                    with self.assertRaisesRegex(ValueError, 'expected 1'):
                        core.transform('Different source context', entry)

    def setUp(self):
        self.temp=tempfile.TemporaryDirectory(prefix='ggfc-')
        self.root=Path(self.temp.name); self.source=self.root/'source';self.source.mkdir()
        self.raw=b'\xef\xbb\xbfAPI_OLD\r\n'; (self.source/'owned.cs').write_bytes(self.raw)
        (self.source/'package.json').write_text('{"name": "owned"}',encoding='utf-8')
        (self.source/'untouched.bin').write_bytes(bytes(range(256)))
        self.profile=dict(identifier='authored_test',privateLicensedSource=False,versionMarker='package.json',versionMarkerContains='"name": "owned"',files=[dict(path='owned.cs',inputNormalizedHashes=[core.sha(b'API_OLD\n')],outputNormalizedHash=core.sha(b'API_NEW\n'),operations=[dict(kind='replace',before='API_OLD',after='API_NEW',expectedMatches=1)])])
        self.original=core.profiles;core.profiles=lambda:[self.profile]

    def tearDown(self):
        core.profiles=self.original;self.temp.cleanup()

    def test_preserves_bom_crlf_originals_and_unlisted_binary(self):
        before=core.inventory(self.source);result=core.prepare('authored_test',self.source,self.root/'output')
        self.assertEqual(before,core.inventory(self.source));self.assertEqual((self.root/'output/owned.cs').read_bytes(),b'\xef\xbb\xbfAPI_NEW\r\n')
        self.assertEqual((self.root/'output/untouched.bin').read_bytes(),bytes(range(256)))
        proof=json.loads(Path(result['manifestPath']).read_text());self.assertEqual(len(proof['files']),3);self.assertEqual(proof['compilation'],'Not checked')

    def test_missing_patch_context_rejects_before_destination_write(self):
        (self.source/'owned.cs').write_bytes(b'unknown\n')
        with self.assertRaisesRegex(ValueError,'expected 1'):core.prepare('authored_test',self.source,self.root/'output')
        self.assertFalse((self.root/'output').exists())

    def test_existing_custom_destination_and_sidecar_preserved(self):
        output=self.root/'output';output.mkdir();(output/'custom').write_bytes(b'keep')
        with self.assertRaises(ValueError):core.prepare('authored_test',self.source,output)
        self.assertEqual((output/'custom').read_bytes(),b'keep')
        proof=Path(str(self.root/'other')+'.GeurtsCompatibilityPreparation.json');proof.write_bytes(b'custom')
        with self.assertRaises(ValueError):core.prepare('authored_test',self.source,self.root/'other')
        self.assertEqual(proof.read_bytes(),b'custom')

    def test_idempotent_prepared_source_remains_exact(self):
        first=core.prepare('authored_test',self.source,self.root/'first');second=core.prepare('authored_test',first['outputRoot'],self.root/'second')
        first_root=Path(first['outputRoot']);second_root=Path(second['outputRoot'])
        self.assertEqual(sorted(core.inventory(first_root)),sorted(core.inventory(second_root)))
        for relative in core.inventory(first_root):self.assertEqual((first_root/relative).read_bytes(),(second_root/relative).read_bytes())

    def test_installed_scope_and_nested_output_rejected(self):
        with self.assertRaisesRegex(ValueError,'installed'):core.prepare('authored_test',self.source,self.root/'Assets'/'output')
        with self.assertRaisesRegex(ValueError,'separate fresh'):core.prepare('authored_test',self.source,self.source/'nested')
        with self.assertRaisesRegex(ValueError,'separate fresh'):core.prepare('authored_test',self.source,core.PACKAGE_ROOT/'private')

    def test_patch_context_count_blocks_but_legacy_digests_do_not(self):
        self.profile['files'][0]['operations'][0]['expectedMatches']=2
        with self.assertRaisesRegex(ValueError,'expected 2'):core.prepare('authored_test',self.source,self.root/'output')
        self.profile['files'][0]['operations'][0]['expectedMatches']=1;self.profile['files'][0]['outputNormalizedHash']='0'*64
        result=core.prepare('authored_test',self.source,self.root/'output')
        self.assertTrue(result['succeeded']);self.assertEqual((self.root/'output/owned.cs').read_bytes(),b'\xef\xbb\xbfAPI_NEW\r\n')

    def test_mixed_newlines_and_non_utf8_rejected(self):
        with self.assertRaisesRegex(ValueError,'Mixed newline'):core.decode(b'a\r\nb\n')
        with self.assertRaises(UnicodeDecodeError):core.decode(b'\xff')

    def test_traversal_and_link_guard(self):
        for value in ('../outside','/root','a\\b','a:b','./a','a//b','CON.txt','trailing.','x?y'):
            with self.assertRaises(ValueError):core.member(self.source,value)
        target=self.root/'linked';
        try:target.symlink_to(self.source,target_is_directory=True)
        except OSError:self.skipTest('Windows symlink privilege unavailable')
        with self.assertRaisesRegex(ValueError,'Linked path'):core.checked(target/'owned.cs')

    def test_distribution_variant_preserves_unrelated_metadata(self):
        raw=b'API_OLD\nDISTRIBUTION_METADATA\n'
        (self.source/'owned.cs').write_bytes(raw)
        entry=self.profile['files'][0]
        entry['additionalHashVariants']=[dict(inputNormalizedHash=core.sha(raw),outputNormalizedHash=core.sha(raw.replace(b'API_OLD',b'API_NEW')))]
        result=core.prepare('authored_test',self.source,self.root/'variant')
        self.assertEqual((Path(result['outputRoot'])/'owned.cs').read_bytes(),raw.replace(b'API_OLD',b'API_NEW'))
        self.assertTrue(core.validate('authored_test',result['outputRoot'])['alreadyCompatible'])

    def test_host_target_metadata_never_claims_native_admission(self):
        self.profile.update(optionalInstalledPackageIdentity='example.optional', requiredNativeTarget='windows_x64')
        checked = core.validate('authored_test', self.source)
        self.assertTrue(checked['admitted'])
        self.assertFalse(checked['nativeRequirementsChecked'])
        self.assertEqual(checked['requiredNativeTarget'], 'windows_x64')
        prepared = core.prepare('authored_test', self.source, self.root/'target-scoped')
        self.assertFalse(prepared['nativeRequirementsChecked'])
        self.assertEqual(prepared['requiredNativeTarget'], 'windows_x64')

    def test_version_marker_and_unknown_identity_rejected(self):
        with self.assertRaisesRegex(ValueError,'Unknown/ambiguous'):core.validate('unknown',self.source)
        (self.source/'package.json').write_text('{"name":"different"}')
        with self.assertRaisesRegex(ValueError,'marker mismatch'):core.validate('authored_test',self.source)


if __name__=='__main__':unittest.main(verbosity=2)
