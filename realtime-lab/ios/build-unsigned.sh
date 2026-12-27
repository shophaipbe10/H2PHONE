#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
command -v xcodegen >/dev/null || { echo 'Install XcodeGen: brew install xcodegen'; exit 1; }
xcodegen generate --spec project.yml
xcodebuild build-for-testing -project H2Lab.xcodeproj -scheme H2Lab \
  -configuration Release -destination 'generic/platform=iOS' \
  -derivedDataPath build/DerivedData CODE_SIGNING_ALLOWED=NO CODE_SIGNING_REQUIRED=NO CODE_SIGN_IDENTITY=''

python3 - <<'PY'
from pathlib import Path
import plistlib, zipfile, shutil, subprocess
root = Path('build/DerivedData/Build/Products/Release-iphoneos')
output = Path('build/export'); output.mkdir(parents=True, exist_ok=True)
# Recent Xcode runners may need these additional testing runtime components
# when installed independently of Xcode's normal test-launch environment.
developer = Path(subprocess.check_output(['xcode-select', '-p'], text=True).strip())
platform = developer / 'Platforms/iPhoneOS.platform/Developer'
frameworks = root / 'H2LabRunner-Runner.app/Frameworks'
frameworks.mkdir(parents=True, exist_ok=True)
for relative in ('usr/lib/lib_TestingInterop.dylib', 'Library/Frameworks/_Testing_Foundation.framework'):
    source = platform / relative
    if source.is_dir():
        shutil.copytree(source, frameworks / source.name, dirs_exist_ok=True)
    elif source.is_file():
        shutil.copy2(source, frameworks / source.name)
for name in ('H2Lab.app', 'H2LabRunner-Runner.app'):
    app = root / name
    if not app.is_dir():
        raise SystemExit(f'Missing product: {app}')
    package = output / name.replace('.app', '-unsigned.ipa')
    with zipfile.ZipFile(package, 'w', zipfile.ZIP_DEFLATED) as z:
        for path in sorted(app.rglob('*')):
            if path.is_file():
                z.write(path, Path('Payload') / app.name / path.relative_to(app))
    with (app / 'Info.plist').open('rb') as f:
        info = plistlib.load(f)
    print(f'{package}: {info["CFBundleIdentifier"]}')
PY
