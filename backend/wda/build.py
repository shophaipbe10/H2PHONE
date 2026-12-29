#!/usr/bin/env python3
"""Build the vendored H2iOS XCTest runner. Native builds require macOS/Xcode."""
from __future__ import annotations
import argparse
import hashlib
import json
from pathlib import Path
import plistlib
import re
import shutil
import subprocess
import sys
import tempfile
import zipfile

ROOT = Path(__file__).resolve().parent
SOURCE = ROOT / 'WebDriverAgent'
DEFAULT_BUNDLE = 'com.haivippow.h2ios.WebDriverAgentRunner'
APP_NAME = 'WebDriverAgentRunner-Runner.app'
EXECUTABLE = 'WebDriverAgentRunner-Runner'
TEST_BUNDLE = 'WebDriverAgentRunner.xctest'


def validate_bundle(value):
    if not re.fullmatch(r'[A-Za-z0-9-]+(?:\.[A-Za-z0-9-]+){2,}', value):
        raise ValueError('Bundle ID must contain at least three non-empty reverse-DNS components')
    if value.endswith('.xctrunner'):
        raise ValueError('Use the base test bundle ID without the .xctrunner suffix; Xcode adds it')
    return value


def source_check():
    origin = json.loads((ROOT / 'upstream.json').read_text(encoding='utf-8'))
    required = ['LICENSE', 'WebDriverAgent.xcodeproj/project.pbxproj',
                'WebDriverAgentRunner/UITestingUITests.m',
                'WebDriverAgentLib/Commands/FBSessionCommands.m',
                'Scripts/embed-runner-icon.sh']
    for name in required:
        if not (SOURCE / name).is_file():
            raise ValueError(f'Missing vendored source: {name}')
    if (SOURCE / '.git').exists():
        raise ValueError('Vendored source must not contain a nested Git repository')
    return origin


def build_command(workspace, derived, bundle, team=None, identity='Apple Development', provisioning=False):
    validate_bundle(bundle)
    command = ['xcodebuild', 'build-for-testing', '-project',
               str(workspace / 'WebDriverAgent.xcodeproj'), '-scheme', 'WebDriverAgentRunner',
               '-configuration', 'Debug', '-sdk', 'iphoneos', '-destination', 'generic/platform=iOS',
               '-derivedDataPath', str(derived), 'ARCHS=arm64', 'ONLY_ACTIVE_ARCH=NO',
               'IPHONEOS_DEPLOYMENT_TARGET=17.0', 'COMPILER_INDEX_STORE_ENABLE=NO',
               'GCC_TREAT_WARNINGS_AS_ERRORS=NO']
    if team:
        if not re.fullmatch(r'[A-Z0-9]{10}', team):
            raise ValueError('Apple Team ID must contain 10 uppercase letters/digits')
        command += [f'DEVELOPMENT_TEAM={team}', 'CODE_SIGN_STYLE=Automatic',
                    f'CODE_SIGN_IDENTITY={identity}']
        if provisioning:
            command += ['-allowProvisioningUpdates']
    else:
        command += ['CODE_SIGNING_ALLOWED=NO', 'CODE_SIGNING_REQUIRED=NO', 'CODE_SIGN_IDENTITY=']
    return command


def configure_source(workspace, bundle):
    validate_bundle(bundle)
    for script in (workspace / 'Scripts').glob('*.sh'):
        script.chmod(script.stat().st_mode | 0o111)
    path = workspace / 'WebDriverAgent.xcodeproj/project.pbxproj'
    source = path.read_text(encoding='utf-8')
    previous = f'PRODUCT_BUNDLE_IDENTIFIER = {DEFAULT_BUNDLE};'
    if previous not in source:
        raise ValueError('The vendored project no longer has the expected runner configurations')
    path.write_text(source.replace(previous, f'PRODUCT_BUNDLE_IDENTIFIER = {bundle};'), encoding='utf-8')
    path = workspace / 'WebDriverAgentLib/Commands/FBSessionCommands.m'
    source = path.read_text(encoding='utf-8')
    path.write_text(source.replace(f'@"{DEFAULT_BUNDLE}"', f'@"{bundle}"'), encoding='utf-8')


def contained(path, parent):
    resolved = path.resolve()
    if resolved == parent.resolve() or parent.resolve() not in resolved.parents:
        raise ValueError(f'Refusing to modify a path outside the staging bundle: {path}')
    return resolved


def remove_item(path, app):
    contained(path, app)
    if path.is_symlink() or path.is_file():
        path.unlink()
    elif path.is_dir():
        shutil.rmtree(path)


def prepare_app(app, bundle, display_name):
    info_path = app / 'Info.plist'
    info = plistlib.loads(info_path.read_bytes())
    expected = bundle + '.xctrunner'
    if info.get('CFBundleIdentifier') != expected:
        raise ValueError(f'Unexpected runner bundle ID: {info.get("CFBundleIdentifier")}; expected {expected}')
    if info.get('CFBundleExecutable') != EXECUTABLE:
        raise ValueError('Unexpected runner executable; the Python XCTest launcher requires the original name')
    plugin = app / 'PlugIns' / TEST_BUNDLE
    if not (plugin / 'Info.plist').is_file():
        raise ValueError('The built app does not contain the XCTest test bundle')
    info['CFBundleDisplayName'] = display_name
    info['CFBundleName'] = display_name
    info['H2iOSAgentVersion'] = '0.1.0'
    info_path.write_bytes(plistlib.dumps(info, fmt=plistlib.FMT_BINARY))
    # iOS 17+ uses XCTest from the mounted developer image for preinstalled launch.
    frameworks = app / 'Frameworks'
    if frameworks.exists():
        for path in list(frameworks.iterdir()):
            if ((path.name.startswith('XC') and path.suffix == '.framework')
                    or path.name in {'Testing.framework', 'libXCTestSwiftSupport.dylib'}):
                remove_item(path, app)
    # We changed bundle contents. Remove old signatures before optionally re-signing.
    for signature in list(app.rglob('_CodeSignature')):
        remove_item(signature, app)
    return info


def run(command):
    print('+ ' + subprocess.list2cmdline([str(item) for item in command]), flush=True)
    subprocess.run([str(item) for item in command], check=True)


def sign_app(app, identity):
    # The enclosing app's provisioning profile is created by the signed Xcode build.
    # Preserve entitlements from Xcode's signature before prepare_app changes it.
    entitlements = app.parent / 'runner-entitlements.plist'
    if not entitlements.is_file() or not (app / 'embedded.mobileprovision').is_file():
        raise ValueError('Signed build requires Xcode entitlements and an embedded provisioning profile')
    nested = [path for path in app.rglob('*')
              if path.suffix in {'.framework', '.xctest', '.dylib'} and not path.is_symlink()]
    for path in sorted(nested, key=lambda p: len(p.parts), reverse=True):
        run(['codesign', '--force', '--sign', identity, '--generate-entitlement-der', path])
    run(['codesign', '--force', '--sign', identity, '--entitlements', entitlements,
         '--generate-entitlement-der', app])
    run(['codesign', '--verify', '--deep', '--strict', app])


def inspect_ipa(ipa, bundle, signed):
    with zipfile.ZipFile(ipa) as archive:
        prefix = f'Payload/{APP_NAME}/'
        names = archive.namelist()
        info = plistlib.loads(archive.read(prefix + 'Info.plist'))
        if info.get('CFBundleIdentifier') != bundle + '.xctrunner':
            raise ValueError('Packaged IPA has a different bundle ID')
        if prefix + EXECUTABLE not in names or prefix + f'PlugIns/{TEST_BUNDLE}/Info.plist' not in names:
            raise ValueError('Packaged IPA is missing the executable or XCTest plugin')
        if signed and prefix + 'embedded.mobileprovision' not in names:
            raise ValueError('Signed IPA has no provisioning profile')
        if any(name.startswith(prefix + 'Frameworks/XC') and '.framework/' in name for name in names):
            raise ValueError('Packaged IPA still contains bundled XCTest frameworks')
        return info


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument('--unsigned', action='store_true', help='Build an IPA that must be signed before installation')
    mode.add_argument('--team', help='Apple development Team ID for a signed build')
    parser.add_argument('--bundle-id', default=DEFAULT_BUNDLE)
    parser.add_argument('--display-name', default='H2iOS Agent')
    parser.add_argument('--identity', default='Apple Development')
    parser.add_argument('--allow-provisioning', action='store_true')
    parser.add_argument('--output', type=Path, default=ROOT / 'out')
    parser.add_argument('--check', action='store_true', help='Check source inputs without Xcode; works on Windows')
    parser.add_argument('--plan', action='store_true', help='Print build configuration without building')
    args = parser.parse_args(argv)
    origin = source_check()
    bundle = validate_bundle(args.bundle_id)
    if not args.display_name.strip() or len(args.display_name) > 64:
        raise ValueError('Display name must contain 1-64 characters')
    if args.allow_provisioning and not args.team:
        raise ValueError('--allow-provisioning requires --team')
    if args.check:
        print(json.dumps({'source': 'ready', 'upstream': origin, 'requires': 'macOS + Xcode; iOS 17+'}, indent=2))
        return 0
    if not (args.unsigned or args.team):
        parser.error('Choose --unsigned or --team TEAM_ID')
    output = args.output.resolve()
    if output == SOURCE.resolve() or SOURCE.resolve() in output.parents:
        raise ValueError('Output must be outside the vendored source tree')
    command = build_command(output / 'work/source', output / 'work/DerivedData', bundle,
                            args.team, args.identity, args.allow_provisioning)
    if args.plan:
        print(json.dumps({'command': command, 'runnerBundleId': bundle + '.xctrunner',
                          'signed': bool(args.team), 'automationOverlayHidden': False}, indent=2))
        return 0
    if sys.platform != 'darwin':
        raise ValueError('Native IPA build requires macOS + Xcode. Use the Build H2iOS WDA GitHub Actions workflow from Windows.')
    if shutil.which('xcodebuild') is None:
        raise ValueError('Select full Xcode with xcode-select; Command Line Tools alone cannot build the runner')
    output.mkdir(parents=True, exist_ok=True)
    run(['xcodebuild', '-version'])
    with tempfile.TemporaryDirectory(prefix='h2ios-wda-', dir=output) as temporary:
        staging = Path(temporary)
        workspace = staging / 'source'
        shutil.copytree(SOURCE, workspace, symlinks=True)
        configure_source(workspace, bundle)
        derived = staging / 'DerivedData'
        run(build_command(workspace, derived, bundle, args.team, args.identity, args.allow_provisioning))
        built_app = derived / 'Build/Products/Debug-iphoneos' / APP_NAME
        if not built_app.is_dir():
            raise ValueError(f'Xcode did not produce {APP_NAME}')
        payload = staging / 'Payload'
        payload.mkdir()
        app = payload / APP_NAME
        shutil.copytree(built_app, app, symlinks=True)
        if args.team:
            result = subprocess.run(['codesign', '-d', '--entitlements', ':-', str(app)],
                                    check=True, capture_output=True)
            # Fail before changing the app if the expected plist is unavailable.
            plistlib.loads(result.stdout)
            (payload / 'runner-entitlements.plist').write_bytes(result.stdout)
        prepare_app(app, bundle, args.display_name)
        if args.team:
            sign_app(app, args.identity)
            (payload / 'runner-entitlements.plist').unlink()
        artifact_name = 'H2iOS-WDA.ipa' if args.team else 'H2iOS-WDA-unsigned.ipa'
        candidate = staging / artifact_name
        run(['ditto', '-c', '-k', '--keepParent', payload, candidate])
        info = inspect_ipa(candidate, bundle, bool(args.team))
        artifact = output / artifact_name
        shutil.copy2(candidate, artifact)
        manifest = {'artifact': artifact_name, 'sha256': hashlib.sha256(artifact.read_bytes()).hexdigest(),
                    'runnerBundleId': info['CFBundleIdentifier'], 'signed': bool(args.team),
                    'upstream': origin, 'automationOverlayHidden': False}
        (output / 'build-manifest.json').write_text(json.dumps(manifest, indent=2) + '\n', encoding='utf-8')
        print(json.dumps(manifest, indent=2))
        print(f'IPA: {artifact}')
    return 0


if __name__ == '__main__':
    try:
        raise SystemExit(main())
    except (ValueError, OSError, subprocess.CalledProcessError, zipfile.BadZipFile) as error:
        print(f'Build failed: {error}', file=sys.stderr)
        raise SystemExit(1)
