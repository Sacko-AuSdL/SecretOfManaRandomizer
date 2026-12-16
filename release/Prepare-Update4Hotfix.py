"""Package the committed Update 4.1 hotfix using the published Update 4 layout.

First run --export, build source/ in Release, then run without --export.
No generation tests, Git mutations, upload or publication are performed here.
"""
from pathlib import Path
import argparse, hashlib, importlib.util, io, json, subprocess, zipfile

ROOT = Path(__file__).resolve().parents[1]
spec = importlib.util.spec_from_file_location('update4', ROOT / 'release/Prepare-Update4.py')
helper = importlib.util.module_from_spec(spec)
spec.loader.exec_module(helper)
helper.STAMP = (2026, 12, 16, 0, 0, 0)
helper.BLOCKED.update({'.000', '.001', '.002', '.oops'})
sha, archive, git = helper.sha, helper.archive, helper.git
BASE_SHA = 'DAE77AA9F95D6F64979FCCDA540C5ABFCD6E9BF5135174E61DC857674CB4892E'
BASE_COMMIT = 'd808dcef41510da03711664a40f8e83f7937b37e'


def main():
    p = argparse.ArgumentParser(__doc__)
    p.add_argument('--candidate', required=True)
    p.add_argument('--export', action='store_true')
    args = p.parse_args()
    base = Path(args.candidate).resolve()
    assert base.is_relative_to(ROOT / '.codex-build')
    head = git('rev-parse', 'HEAD').decode().strip()
    assert subprocess.run(helper.GIT + ['merge-base', '--is-ancestor', BASE_COMMIT, head]).returncode == 0
    committed = zipfile.ZipFile(io.BytesIO(git('-c', 'core.autocrlf=false', 'archive', '--format=zip', 'HEAD')))
    names = list(filter(None, git('ls-files', '-z', '--', 'SoMRandomizer', 'SoMRandomizer.sln', 'LICENSE', 'README.md', 'docs/releases').decode().split('\0')))
    inputs = {n: committed.read(n) for n in names}
    for name, data in inputs.items():
        assert not any(x in {'bin', 'obj', '.git', '.codex-build'} for x in Path(name).parts), name
        assert Path(name).suffix.lower() not in helper.BLOCKED, name
        if Path(name).suffix.lower() in {'.cs', '.md', '.json', '.csproj', '.sln', '.config'}:
            assert not helper.PRIVATE.search(data), name
    source = base / 'source'
    if args.export:
        assert not source.exists(), 'Do not overwrite a source export'
        for name, data in inputs.items():
            target = source / name
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_bytes(data)
        print(json.dumps({'ExportedSourceCommit': head, 'SourceFiles': len(inputs)}))
        return
    for name, data in inputs.items():
        assert (source / name).read_bytes() == data, 'Built/exported source differs: ' + name
    old = base / 'base/SecretOfManaRandomizer-Alpha-0.1-Update4.zip'
    assert sha(old.read_bytes()) == BASE_SHA
    with zipfile.ZipFile(old) as z:
        package = {n: z.read(n) for n in z.namelist() if not n.startswith('Source/') and n not in {'SHA256SUMS.txt', 'RELEASE-SCOPE.json', 'RELEASE.json'} and not n.endswith(('.dll', '.exe', '.exe.config'))}
        old_binaries = {n: z.read(n) for n in z.namelist() if '/' not in n and n.endswith(('.dll', '.exe', '.exe.config'))}
        old_release = json.loads(z.read('RELEASE.json'))
    build = base / 'build-release'
    binaries = {f.name: f.read_bytes() for f in build.iterdir() if f.is_file() and (f.suffix.lower() == '.dll' or f.name in {'SoMRandomizer.exe', 'SoMRandomizer.exe.config'})}
    assert set(binaries) == set(old_binaries), 'Unexpected runtime file list'
    for name, data in binaries.items():
        if name != 'SoMRandomizer.exe':
            assert data == old_binaries[name], 'Dependency/config changed: ' + name
    assert binaries['SoMRandomizer.exe'] != old_binaries['SoMRandomizer.exe']
    package.update(binaries)
    docs = {'README.md':'README.md', 'docs/releases/Alpha-0.1-Update-4.1.md':'Changelog.md',
            'docs/releases/Update-4-Known-Issues.md':'KnownIssues.md', 'docs/releases/Update-4-Player-Guide.md':'PlayerGuide.md',
            'docs/releases/Update-4.1-Verification.md':'Verification.md', 'docs/releases/Update-4-Checksum.md':'Checksum.md'}
    for src, dst in docs.items():
        package[dst] = inputs[src]
    for src, dst in docs.items():
        package['README.md'] = package['README.md'].replace(src.encode(), dst.encode())
    release = dict(old_release)
    release.update(Version='0.1.0-alpha.4.1', Title='Alpha 0.1 Update 4.1', ProposedTag='v0.1.0-alpha.4.1',
                   SourceCommit=head, Status='Accepted hotfix release package', EXESHA256=sha(binaries['SoMRandomizer.exe']),
                   Verification='Final committed-source Release build plus reused accepted hotfix evidence; see Verification.md',
                   BaseTag='v0.1.0-alpha.4', BaseCommit=BASE_COMMIT, BasePackageSHA256=BASE_SHA,
                   WorldMapCaveat='Intermittent Cannon Travel world-map corruption remains under observation')
    manifest = {'Release': release['Title'], 'Version': release['Version'], 'SettingsSchema':'1.49', 'SourceCommit':head,
                'ExportPolicy':'Exact committed source bytes, identical to compiler inputs',
                'Files':[{'Path':n, 'SHA256':sha(b)} for n,b in sorted(inputs.items())]}
    manifest_bytes = (json.dumps(manifest, indent=2)+'\n').encode()
    source_entries = dict(inputs)
    source_entries['RELEASE-SOURCE-MANIFEST.json'] = manifest_bytes
    source_zip = archive(source_entries)
    package['Source/Alpha-0.1-Update-4.1-source.zip'] = source_zip
    package['RELEASE-SCOPE.json'] = manifest_bytes
    release['SourceArchiveSHA256'] = sha(source_zip)
    package['RELEASE.json'] = (json.dumps(release,indent=2)+'\n').encode()
    for name, data in package.items():
        assert not any(x in {'tests','.git','obj','bin','.codex-build'} for x in Path(name).parts), name
        assert Path(name).suffix.lower() not in helper.BLOCKED, name
        if Path(name).suffix.lower() in {'.md','.json','.txt'}:
            assert not helper.PRIVATE.search(data), name
    package['SHA256SUMS.txt'] = ''.join(sha(b).lower()+'  '+n+'\n' for n,b in sorted(package.items())).encode()
    out = base / 'artifacts'
    out.mkdir(exist_ok=True)
    target = out / 'SecretOfManaRandomizer-Alpha-0.1-Update4.1.zip'
    assert not target.exists(), 'Never overwrite a release ZIP'
    payload = archive(package)
    target.write_bytes(payload)
    with zipfile.ZipFile(io.BytesIO(payload)) as z:
        assert z.testzip() is None
        assert all(z.read(n)==b for n,b in package.items())
    digest = sha(payload)
    target.with_suffix('.zip.sha256').write_bytes((digest+'  '+target.name+'\n').encode())
    notes = committed.read('docs/releases/Update-4.1-GitHub-Release-Notes.md')
    assert notes.count(b'{{ZIP_SHA256}}') == 1
    (out / 'GitHubReleaseNotes.md').write_bytes(notes.replace(b'{{ZIP_SHA256}}',digest.encode()))
    print(json.dumps({'Path':str(target),'SHA256':digest,'Files':len(package),'SourceFiles':len(inputs),
                      'SourceCommit':head,'UnchangedDependencies':len(binaries)-1,'EXESHA256':release['EXESHA256']},indent=2))

if __name__ == '__main__':
    main()
