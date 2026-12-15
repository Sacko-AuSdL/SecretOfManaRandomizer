# Update 4 repository scope audit

The release review started at `3165e97` with 54 modified tracked files and a
preservation inventory of 308 dirty/untracked regular files. Full file hashes,
status and dispositions are retained locally under
`.codex-build/alpha-update4-20261215/working-tree-audit.json`. The working source
comparison normalized BOM/EOL for review only; it did not rewrite those files.

## Included

- Completed, accepted production work was already in Git. Its history since
  `v0.1.0-alpha.3` was reviewed and is summarized in the Update 4 changelog.
- The pending project-level System.Text.Json 8.0.6 correction and existing lock
  file were reviewed, restored in locked mode, built and committed separately.
- A genuine Windows .NET Framework CLI failure discovered during release testing
  received one scoped dictionary-enumeration correction and an exact-seed test.
- Release identifiers, README, player/changelog/known-issue/verification documents,
  focused integration checks and the allowlisted package builder are included.

## Preserved, not blindly staged or shipped

- Most modified production files differ only in encoding, whitespace, comments or
  order of already accepted configuration entries. Release export uses committed
  accepted source, not a bulk copy of the development tree.
- Mixed RomGenerator and OpenWorldGenerator hunks register optional Weapon Power
  or Death Link work. Settings/UI additions and their untracked implementations
  are preserved locally and excluded from this candidate.
- Registry assessment APIs depend on local untracked research helpers. Those APIs
  and manual-mask expansions are not required by production and are excluded.
- Eight authentic-arena prototypes remain disabled; no selector activation or new
  redirect is introduced. Affine-slime and other experimental sources remain
  untouched and unactivated.
- Historical Alpha documents/scripts, dashboard changes, acceptance CSV edits,
  legacy test harness updates, ROMs, saves and generated diagnostics remain local.
  They are not swept into either a release commit or the player archive.

The final application source is verified against the committed build snapshot,
allowing only Git's LF/CRLF export conversion. Exact compiled bytes and committed
hashes are retained in the source package manifest.
Only selected owned hunks are staged where release files share a dirty file.
The original experimental changes, accepted diagnostic ROMs and player saves are
preserved. There is no reset, stash, clean, merge, worktree, push, tag or release.
