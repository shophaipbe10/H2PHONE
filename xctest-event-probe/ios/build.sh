#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
command -v xcodegen >/dev/null || { echo 'Requires macOS, Xcode and XcodeGen'; exit 1; }
xcodegen generate --spec project.yml
xcodebuild build-for-testing -project H2EventProbe.xcodeproj -scheme H2EventProbe \
  -configuration Release -destination 'generic/platform=iOS' \
  -derivedDataPath build/DerivedData CODE_SIGNING_ALLOWED=NO CODE_SIGNING_REQUIRED=NO CODE_SIGN_IDENTITY=''
python3 - <<'PY'
from pathlib import Path
import zipfile, shutil, subprocess
root = Path('build/DerivedData/Build/Products/Release-iphoneos')
output = Path('build/export'); output.mkdir(parents=True, exist_ok=True)
developer = Path(subprocess.check_output(['xcode-select', '-p'], text=True).strip())
platform = developer / 'Platforms/iPhoneOS.platform/Developer'
frameworks = root / 'H2EventProbeRunner-Runner.app/Frameworks'
frameworks.mkdir(parents=True, exist_ok=True)
for relative in ('usr/lib/lib_TestingInterop.dylib', 'Library/Frameworks/_Testing_Foundation.framework'):
    source = platform / relative
    if source.is_dir(): shutil.copytree(source, frameworks / source.name, dirs_exist_ok=True)
    elif source.is_file(): shutil.copy2(source, frameworks / source.name)
for name in ('H2EventProbe.app', 'H2EventProbeRunner-Runner.app'):
    app = root / name
    if not app.is_dir(): raise SystemExit(f'Missing build product: {app}')
    archive = output / name.replace('.app', '-unsigned.ipa')
    with zipfile.ZipFile(archive, 'w', zipfile.ZIP_DEFLATED) as z:
        for p in sorted(app.rglob('*')):
            if p.is_file(): z.write(p, Path('Payload') / name / p.relative_to(app))
    print(archive)
print('Unsigned packages only. No device was installed, launched or tested.')
PY
