# Update 4 RC3 Hash check

The file-select screen shows **eight uppercase hexadecimal characters**. RC3
combines the full seed, a complete canonical settings snapshot and the existing
final gameplay-RNG verification component with SHA-256, truncated to 32 bits.
Race Mode is included as a setting; its former `r` display prefix is unnecessary.

## Settings coverage

All registered Randomizer options participate automatically: gameplay, cosmetic,
inactive, spoiler/debug options, all modes and Plando. There is no hand-maintained
inclusion list. RC3's automated coverage test discovers **169 settings** and
changes each value independently to verify a changed checksum. New registered
settings/modes are discovered by the same test and serializer. Dynamically
supplied serialized options and custom parameters are also included.

Only application-local data is marked separately: source/output paths, build
timestamp, UI generation progress and the raw options-text wrapper. The wrapper's
parsed option values are included, so rearranging its text does not create false
mismatches. Window positions are not Randomizer options.

The canonical representation is key-sorted using ordinal ordering and encodes
length-prefixed UTF-8 fields. Registered defaults fill omitted legacy options;
equivalent boolean/numeric spellings are normalized independently of culture.
Inactive-mode options from the complete UI options string are retained. The
effective active/common values remain authoritative if an API caller has a stale
text wrapper, and conflicting serialized values are also retained in the checksum.
Nothing in the serialized configuration is silently discarded. The snapshot is
captured before generation resolves any settings.
The UI also retains nondefault inactive magic-damage percentages, so copied
options reproduce those values instead of silently resetting them.

Plando's obfuscated/plain forms and independent-key ordering are normalized.
Repeated-key value order is preserved because it can be meaningful; ignored or
unknown serialized content is not silently discarded. Identical seed, canonical
settings and generation state produce identical checksums.

## Determinism and limitations

The title processor consumes **exactly the same eight RNG draws as before**.
Canonicalization and hashing consume none. RC3 changes the title hash bytes,
not boss assignments, item placement, gameplay patches or progression logic.
RC1/RC2 displayed hashes intentionally differ from RC3's new algorithm.

A 32-bit display fingerprint has unavoidable collisions. Distinct configurations
can occasionally share it (roughly one in 2^32 for an independently random pair).
The automated mutation test checks the actual registered settings, not a
mathematical guarantee for every possible input. This short display is not a
cryptographic integrity or authentication guarantee. Use the complete ROM or
release ZIP **SHA-256** when exact artifact identity matters.

The settings-string schema remains `version=1.49`; no new setting is needed.
Crystal Orb Weapon Colors remain derived from the existing Orb requirements.
