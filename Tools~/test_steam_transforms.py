"""Authored transformation shapes exercise count and forwarding safety without vendor bodies."""
import unittest
import steam_transforms


class SteamTransformSafetyTests(unittest.TestCase):
    def source(self):
        return ('#if !DISABLESTEAMWORKS\nusing System;\nnamespace Authored {\n\tclass NativeMethods {\n'
                '#if UNITY_EDITOR_64\n#define AUTHORED_WIDTH\n#endif\n'
                '#if STEAMWORKS_WIN && STEAMWORKS_X64\nconst string Width = "native64";\n#endif\n'
                '#region Authored\n\t\t[DllImport(NativeLibraryName, EntryPoint="Authored")]\n'
                '\t\tpublic static extern int Invoke(ref int value, [Out] byte[] output);\n'
                '#endregion\n\t}\n}\n\n#endif // !DISABLESTEAMWORKS\n')

    def test_admitted_binding_shape_keeps_both_widths_and_forwarding(self):
        output = steam_transforms.bindings(self.source(), 1)
        self.assertIn('Native64.Invoke(ref value, output)', output)
        self.assertIn('Native32.Invoke(ref value, output)', output)
        self.assertIn('public static int Invoke(ref int value, [Out] byte[] output)', output)

    def test_exact_expected_method_inventory_is_enforced(self):
        with self.assertRaisesRegex(ValueError, 'inventory'):
            steam_transforms.bindings(self.source(), 2)

    def test_argument_forwarding_keeps_ref_and_strips_parameter_attributes(self):
        self.assertEqual(steam_transforms.split_arguments('ref int value, [Out] byte[] output'), 'ref value, output')

    def test_unrecognized_parameter_refuses_output(self):
        with self.assertRaisesRegex(ValueError, 'Unknown native parameter'):
            steam_transforms.split_arguments('[Out]')

    def test_unknown_binding_footer_refuses_output(self):
        with self.assertRaisesRegex(ValueError, 'footer'):
            steam_transforms.bindings('unrecognized source', 1)

    def test_unknown_callback_width_shape_refuses_output(self):
        with self.assertRaisesRegex(ValueError, 'directive count'):
            steam_transforms.callbacks('unrecognized source', 4)


if __name__ == '__main__':
    unittest.main(verbosity=2)
