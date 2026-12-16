# Cannon Travel program bank

The Snes9x trace from seed `C09125C76CCC514F` reached Cannon initialization at
`$C0:8038`. The short jump at `$B5E3` preserved bank `$C0`, so the terrain
loader's `JSR $0B00` ran ROM menu code at `$C0:0B00` instead of the native
WRAM decompressor. The patched entry replays the native initializer and
continues at `$00:803C` with the correct program bank.

The targeted Mesen replay forced the traced bank at the Cannon entry. The
baseline had 14,116 incorrect interior terrain entries and the patched run had
zero. The replay used controller input for Craft and Cannon with a diagnostic
native door between the maps.

Manual Snes9x acceptance: the player loaded the original pre-Watts state with
the corrected exact-seed ROM, entered Craft, cancelled without purchasing,
and took the Cannon to Gaia's Navel. Watts and the world map displayed
correctly. Accepted ROM SHA-256:
`BED4E3EF14DAFBB1A1006A2D74F07C362D676A5FA67DD0F02B7383D7EB33181F`.
