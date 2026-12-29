import importlib.util
import json
from pathlib import Path
import plistlib
import tempfile
import unittest
import xml.etree.ElementTree as ET
import zipfile

SPEC = importlib.util.spec_from_file_location('wda_build', Path(__file__).resolve().parents[1] / 'build.py')
build = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(build)


class BuildSourceTests(unittest.TestCase):
    def test_vendored_project_and_scheme_inputs_are_complete(self):
        origin = build.source_check()
        self.assertEqual(origin['commit'], '02cb92f0e93c8b021443bcbb8eeb80932c113220')
        ET.parse(build.SOURCE / 'WebDriverAgent.xcodeproj/xcshareddata/xcschemes/WebDriverAgentRunner.xcscheme')
        plistlib.loads((build.SOURCE / 'WebDriverAgentRunner/Info.plist').read_bytes())

    def test_signing_modes_do_not_mix_unsigned_and_automatic_signing(self):
        unsigned = build.build_command(Path('source'), Path('derived'), build.DEFAULT_BUNDLE)
        self.assertIn('CODE_SIGNING_ALLOWED=NO', unsigned)
        self.assertNotIn('-allowProvisioningUpdates', unsigned)
        signed = build.build_command(Path('source'), Path('derived'), build.DEFAULT_BUNDLE,
                                     'ABCDE12345', provisioning=True)
        self.assertIn('DEVELOPMENT_TEAM=ABCDE12345', signed)
        self.assertIn('-allowProvisioningUpdates', signed)
        self.assertNotIn('CODE_SIGNING_ALLOWED=NO', signed)

    def test_bundle_id_is_a_base_identifier_and_not_a_command_or_runner_suffix(self):
        for value in ['x', 'com..agent', 'com.example.agent.xctrunner', 'com.example.agent;exit']:
            with self.assertRaises(ValueError):
                build.validate_bundle(value)


class PackagingTests(unittest.TestCase):
    def fixture(self, parent):
        app = parent / build.APP_NAME
        plugin = app / 'PlugIns' / build.TEST_BUNDLE
        plugin.mkdir(parents=True)
        (plugin / 'Info.plist').write_bytes(plistlib.dumps({'CFBundleIdentifier': build.DEFAULT_BUNDLE}))
        info = {'CFBundleIdentifier': build.DEFAULT_BUNDLE + '.xctrunner',
                'CFBundleExecutable': build.EXECUTABLE}
        (app / 'Info.plist').write_bytes(plistlib.dumps(info))
        (app / build.EXECUTABLE).write_bytes(b'fixture executable; not an iOS binary')
        for name in ['XCTest.framework', 'XCUIAutomation.framework', 'Testing.framework',
                     'WebDriverAgentLib.framework']:
            directory = app / 'Frameworks' / name
            directory.mkdir(parents=True)
            (directory / 'fixture').write_bytes(b'test')
        (app / 'Frameworks/libXCTestSwiftSupport.dylib').write_bytes(b'test')
        signature = app / '_CodeSignature'
        signature.mkdir()
        (signature / 'CodeResources').write_bytes(b'old signature')
        return app

    def archive(self, app, destination):
        with zipfile.ZipFile(destination, 'w') as archive:
            for path in app.rglob('*'):
                if path.is_file():
                    archive.write(path, 'Payload/' + path.relative_to(app.parent).as_posix())

    def test_package_preserves_wda_framework_and_test_plugin_and_drops_xctest_copies(self):
        with tempfile.TemporaryDirectory() as folder:
            parent = Path(folder)
            app = self.fixture(parent)
            info = build.prepare_app(app, build.DEFAULT_BUNDLE, 'H2iOS Agent')
            self.assertEqual(info['CFBundleDisplayName'], 'H2iOS Agent')
            self.assertEqual(info['CFBundleExecutable'], build.EXECUTABLE)
            self.assertTrue((app / 'Frameworks/WebDriverAgentLib.framework').is_dir())
            self.assertFalse((app / 'Frameworks/XCTest.framework').exists())
            self.assertFalse((app / '_CodeSignature').exists())
            artifact = parent / 'fixture.ipa'
            self.archive(app, artifact)
            self.assertEqual(build.inspect_ipa(artifact, build.DEFAULT_BUNDLE, False)['CFBundleName'], 'H2iOS Agent')
            with self.assertRaises(ValueError):
                build.inspect_ipa(artifact, build.DEFAULT_BUNDLE, True)

    def test_unexpected_bundle_is_rejected_before_modification(self):
        with tempfile.TemporaryDirectory() as folder:
            app = self.fixture(Path(folder))
            original = (app / 'Info.plist').read_bytes()
            with self.assertRaises(ValueError):
                build.prepare_app(app, 'com.other.WebDriverAgentRunner', 'Other')
            self.assertEqual((app / 'Info.plist').read_bytes(), original)

    def test_cleanup_cannot_escape_staging_bundle(self):
        with tempfile.TemporaryDirectory() as folder:
            parent = Path(folder)
            app = self.fixture(parent)
            outside = parent / 'keep.txt'
            outside.write_text('keep')
            with self.assertRaises(ValueError):
                build.remove_item(outside, app)
            self.assertEqual(outside.read_text(), 'keep')


if __name__ == '__main__':
    unittest.main()
