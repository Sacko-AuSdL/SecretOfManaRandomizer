"""Package only verified, committed Update 4 inputs; no ROMs or local experiments.

Usage: python release/Prepare-Update4.py --candidate .codex-build/alpha-update4-20261215
Build the isolated source/ Release first and run tests/AlphaUpdate4.Tests.ps1.
This follows the earlier Alpha convention: runnable files, curated player docs,
buildable source ZIP, actual dependency licenses, release manifest and hashes.
It does not build, stage, commit, tag, access the network or publish anything.
"""
from pathlib import Path
import argparse, hashlib, io, json, re, subprocess, zipfile
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
GIT = ['git', '-c', 'safe.directory=' + ROOT.as_posix(), '-C', str(ROOT)]
sha = lambda b: hashlib.sha256(b).hexdigest().upper()
git = lambda *a: subprocess.check_output(GIT + list(a))
STAMP = (2026, 12, 15, 0, 0, 0)
BLOCKED = {'.sfc', '.smc', '.srm', '.mss', '.state', '.sav', '.pdb', '.log', '.tmp'}
PRIVATE = re.compile(rb'(?i)apzca|D:[\\/]views[\\/]tools[\\/]bots|C:[\\/]Users[\\/]')

def archive(entries):
    out = io.BytesIO()
    with zipfile.ZipFile(out, 'w', compression=zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for name, data in sorted(entries.items()):
            assert '..' not in Path(name).parts and not Path(name).is_absolute(), name
            assert Path(name).suffix.lower() not in BLOCKED, name
            info = zipfile.ZipInfo(name, STAMP)
            info.compress_type = zipfile.ZIP_DEFLATED
            info.external_attr = 0o100644 << 16
            z.writestr(info, data)
    return out.getvalue()

def main():
    p = argparse.ArgumentParser()
    p.add_argument('--candidate', required=True)
    p.add_argument('--check-only', action='store_true', help='Validate inputs without writing a candidate ZIP')
    p.add_argument('--candidate-number', type=int, default=1)
    args = p.parse_args()
    assert 1 <= args.candidate_number <= 99
    base = Path(args.candidate).resolve()
    assert base.is_relative_to(ROOT / '.codex-build'), 'Keep the candidate inside the workspace'
    build, source = base / 'build-release', base / 'source'
    results = json.loads((base / 'verification-final/results.json').read_text(encoding='utf-8-sig'))
    assert results['Allowed'] == 1444 and results['Blocked'] == 0
    assert len(results['Cases']) == 6 and all(c['Logic'] == 'passed' and c['CLIExit'] == 0 for c in results['Cases'])
    assert results['Cases'][2]['SHA256'] == results['Cases'][5]['SHA256']
    assert (base / 'framework-regression/results.json').exists()
    checksum = None
    if (source / 'SoMRandomizer/processing/common/SeedChecksum.cs').exists():
        checksum = json.loads((base / 'checksum-coverage/results.json').read_text(encoding='utf-8-sig'))
        assert checksum['SettingsCount'] == len(set(checksum['Settings'])) and checksum['SettingsCount'] > 0
        equivalence = json.loads((base / 'gameplay-equivalence.json').read_text(encoding='utf-8-sig'))
        assert equivalence['GameplayUnchanged'] and equivalence['OrderEquivalent'] and equivalence['CraftingHashesDiffer']
    for log in ['coexistence.log', 'crafting-settings.log', 'removal-settings.log']:
        text = (base / log).read_text(encoding='utf-8-sig')
        assert 'PASS' in text and not re.search(r'(?m)^\s*(Exception:|.*\.ps1:.*Error|FAIL)', text), log
    head = git('rev-parse', 'HEAD').decode().strip()
    committed = zipfile.ZipFile(io.BytesIO(git('-c', 'core.autocrlf=false', 'archive', '--format=zip', 'HEAD')))
    tracked = git('ls-files', '-z', '--', 'SoMRandomizer', 'SoMRandomizer.sln', 'LICENSE', 'README.md', 'docs/releases').decode().split('\0')
    inputs = {}
    canonical = {}
    for name in filter(None, tracked):
        assert not any(part in {'bin', 'obj', '.git', '.codex-build'} for part in Path(name).parts), name
        data = committed.read(name)
        canonical[name] = sha(data)
        # Compare actual compiler inputs, not the dirty development tree.
        if name.startswith('SoMRandomizer/') or name == 'SoMRandomizer.sln':
            built = (source / name).read_bytes()
            if built != data:
                assert Path(name).suffix.lower() in {'.cs', '.csproj', '.sln', '.resx', '.config', '.xml', '.txt', '.json', '.md'}, name
                assert built.replace(b'\r\n', b'\n') == data.replace(b'\r\n', b'\n'), 'Built source differs from committed source: ' + name
            # Bundle the exact bytes that were compiled, including Git's Windows
            # archive line-ending conversion. No feature or binary substitutions.
            data = built
        assert Path(name).suffix.lower() not in BLOCKED, name
        if Path(name).suffix.lower() in {'.cs', '.md', '.json', '.csproj', '.sln', '.config'}:
            assert not PRIVATE.search(data), 'Private path in source: ' + name
        inputs[name] = data
    manifest = {'Release': 'Alpha 0.1 Update 4', 'Version': '0.1.0-alpha.4',
                'SettingsSchema': '1.49', 'SourceCommit': head,
                'ExportPolicy': 'Exact compiled bytes; CRLF/LF-only Git export conversion allowed and both hashes recorded',
                'Files': [{'Path': n, 'SHA256': sha(b), 'CommittedSHA256': canonical[n]} for n, b in sorted(inputs.items())]}
    manifest_bytes = (json.dumps(manifest, indent=2) + '\n').encode()
    src_entries = dict(inputs)
    src_entries['RELEASE-SOURCE-MANIFEST.json'] = manifest_bytes
    package = {'Source/Alpha-0.1-Update-4-source.zip': archive(src_entries),
               'RELEASE-SCOPE.json': manifest_bytes}
    for file in sorted(build.iterdir()):
        if file.is_file() and (file.name in {'SoMRandomizer.exe', 'SoMRandomizer.exe.config'} or file.suffix.lower() == '.dll'):
            package[file.name] = file.read_bytes()
    assert 'SoMRandomizer.exe' in package and 'System.Text.Json.dll' in package
    docs = {'LICENSE': 'LICENSE', 'README.md': 'README.md',
            'docs/releases/Alpha-0.1-Update-4.md': 'Changelog.md',
            'docs/releases/Update-4-Known-Issues.md': 'KnownIssues.md',
            'docs/releases/Update-4-Player-Guide.md': 'PlayerGuide.md',
            'docs/releases/Update-4-Verification.md': 'Verification.md'}
    if checksum:
        docs['docs/releases/Update-4-Checksum.md'] = 'Checksum.md'
    for source_name, dest_name in docs.items():
        package[dest_name] = committed.read(source_name)
    # Player ZIP uses flat document names; the source README retains repo links.
    for source_name, dest_name in docs.items():
        package['README.md'] = package['README.md'].replace(source_name.encode(), dest_name.encode())
    assets = json.loads((source / 'SoMRandomizer/obj/project.assets.json').read_text(encoding='utf-8-sig'))
    cache = Path(next(iter(assets['packageFolders'])))
    assert 'System.Text.Json/8.0.6' in assets['libraries']
    assert package['System.Text.Json.dll'] == (cache / 'system.text.json/8.0.6/lib/net462/System.Text.Json.dll').read_bytes()
    notices = ['# Third-party notices', '', 'Application: LGPL-2.1-or-later; see LICENSE and bundled buildable source.',
               'Dependencies retain their licenses. Build-only targeting packs are not redistributed.', '']
    for name, library in sorted(assets['libraries'].items()):
        if library['type'] != 'package' or name.startswith('Microsoft.NETFramework.ReferenceAssemblies'):
            continue
        folder = cache / library['path']
        nuspec = next(folder.glob('*.nuspec'))
        metadata = next(e for e in ET.parse(nuspec).iter() if e.tag.split('}')[-1] == 'metadata')
        fields = {e.tag.split('}')[-1]: ''.join(e.itertext()) for e in metadata}
        notices.append('- ' + name + '; authors: ' + fields.get('authors', '') + '; license: ' + fields.get('license', fields.get('licenseUrl', '')))
        files = [f for f in folder.iterdir() if f.is_file() and re.search(r'license|notice', f.name, re.I)]
        assert files, 'Missing dependency license: ' + name
        for f in files:
            package['ThirdPartyLicenses/' + name.replace('/', '-') + '/' + f.name] = f.read_bytes()
    package['THIRD-PARTY-NOTICES.md'] = ('\n'.join(notices) + '\n').encode()
    profiles = {
        'Conservative': 'version=1.49 mode=open opBosses=random opLogic=restrictive opFlammieDrumInLogic=yes',
        'New-Features': results['Cases'][2]['Options'],
        'Weapon-Orbs': results['Cases'][3]['Options'],
    }
    for name, options in profiles.items():
        assert not re.search(r'plandoSettings|testOnly|opStartLevel|opStartGold', options)
        package['StarterSettings/' + name + '.options.txt'] = (options + '\n').encode()
    package['StarterSettings/README.md'] = b'# Starter settings\n\nPaste a complete options line into the Open World options box. Use your own seed. These are normal gameplay settings without diagnostic grants or forced boss assignments. New-Features and Weapon-Orbs were validated through the standalone production CLI and reachability solver.\n'
    release = {'Version': '0.1.0-alpha.4', 'Title': 'Alpha 0.1 Update 4',
               'ProposedTag': 'v0.1.0-alpha.4', 'SourceCommit': head,
               'SettingsSchema': '1.49', 'AllowedPairs': 1444, 'BlockedPairs': 0,
               'ExistingRedirects': 18, 'NewRedirects': 0,
               'EXESHA256': sha(package['SoMRandomizer.exe']),
               'SourceArchiveSHA256': sha(package['Source/Alpha-0.1-Update-4-source.zip']),
               'Status': 'Prepared for final approval; not tagged or published',
               'Verification': 'See Verification.md; native Windows CLI plus reused manual acceptance',
               'DependencyRestore': 'Locked offline cache restore; no fresh online vulnerability audit claimed'}
    package['RELEASE.json'] = (json.dumps(release, indent=2) + '\n').encode()
    if checksum:
        release['ChecksumSettingsCovered'] = checksum['SettingsCount']
        release['HashCheck'] = '8 uppercase hex digits; canonical seed/settings/Plando plus existing RNG verification; 32-bit collisions possible'
        package['RELEASE.json'] = (json.dumps(release, indent=2) + '\n').encode()
        package['ChecksumCoverage.json'] = (json.dumps(checksum, indent=2) + '\n').encode()
    for name, data in package.items():
        assert not any(x in {'tests', '.git', 'obj', 'bin', '.codex-build'} for x in Path(name).parts), name
        assert Path(name).suffix.lower() not in BLOCKED, name
        if Path(name).suffix.lower() in {'.md', '.json', '.txt'}:
            assert not PRIVATE.search(data), 'Private path in player package: ' + name
    package['SHA256SUMS.txt'] = (''.join(sha(b).lower() + '  ' + n + '\n' for n, b in sorted(package.items()))).encode()
    if args.check_only:
        print('PASS package preflight:', len(package), 'files;', len(inputs), 'verified committed/exported source inputs; dependency licenses and private-file exclusions')
        return
    out = base / 'artifacts'
    out.mkdir(exist_ok=True)
    target = out / ('SecretOfManaRandomizer-Alpha-0.1-Update-4-RC' + str(args.candidate_number) + '.zip')
    assert not target.exists(), 'Never overwrite an existing candidate'
    data = archive(package)
    target.write_bytes(data)
    target.with_suffix('.zip.sha256').write_text(sha(data).lower() + '  ' + target.name + '\n', encoding='utf-8')
    with zipfile.ZipFile(io.BytesIO(data)) as z:
        assert z.testzip() is None
        for name, expected in package.items():
            assert z.read(name) == expected, name
    print(json.dumps({'Path': str(target), 'SHA256': sha(data), 'Files': len(package),
                      'SourceFiles': len(inputs), 'SourceCommit': head, 'EXESHA256': release['EXESHA256']}, indent=2))

if __name__ == '__main__':
    main()
