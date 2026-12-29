# Tairead's Alpha 4.3 Hexas reproduction

The original user-supplied artifacts for seed `EFEDC836053CE5D2` were read only. The reported emulator was Snes9x 1.60 for Windows. The separate Watermelon background report has no corresponding savestate in this delivery.

| Original artifact | SHA-256 |
| --- | --- |
| `Secret of Mana (USA)[EFEDC836053CE5D2].sfc` | `E46B84C9B94AC6C1A73F4F8CBB56AD1740D1DD825134E1C7B30EA4B205D48BE3` |
| `Secret of Mana (USA)[EFEDC836053CE5D2].000` | `397F6E841AF590A142EEE4BF7DB25BC852D9DAE582454343AB5332929647A6D5` |

The map object on physical map 418 is Watermelon (`$6E`) with completion event `$4A2`. The snapshot has no live boss and has the cleared state `$44=6`. The party is in the north alcove and the last transition was `$3DF` into that arena. All seven lower-palace Orb flags `$E8–$EE` are one. Mana Fortress flag `$75` is zero.

The existing indexed exit resolves marker `$BF` on BG1 to trigger-table entry `$BDD`, which is door `$3DD` to map 419. The exact ROM's composed grid in state 6 and the original snapshot's cached grid assign ordinary IDs `$0B/$0F/$13` to the north marker cells (columns 14–16, rows 7–10). At column 15, row 10 the tile is `$13`. The arena compositor retained its collision but lost indexed-event identity, the same mechanism fixed in `02c4d0e`. Other cells use the same ordinary IDs, so globally remapping them would introduce unintended doors.

The recovery applies the `02c4d0e` marker scheme to the exact packed data of the original ROM. It only relabels native marker cells in the two map 418 states, copies the original definitions and collision records to reserved IDs, and scopes recognition of the reserved aliases to map 418 BG1 at both original tile consumers. The 223 changed ROM bytes do not affect event scripts, door records, assignments, item placements or the seed. The recovery snapshot updates 84 cached BG1 marker, definition and collision bytes. Its CPU state, other memory, VRAM, progression and reward flags, and embedded SRAM are unchanged. The original snapshot remains compatible as a checkpoint but retains its stale map cache until an arena reload.

## Playback evidence

- **Original ROM with the snapshot's native SRAM**. Native Continue entered map 431 via door `$3DE`, with Hexas still cleared. Controller movement through `$3DF` entered map 418. Holding north at the center stalled at `(248,116)` with packed tile `$13` and no transition.
- **Recovery ROM with the same SRAM**. The identical route entered map 419 via `$3DD`. With all seven original Orb flags, walking north started the native `$3F6` transition to map 237, whose boss is Kilroy. Controller combat reached the native reward and `$3F7` return, then raised Fortress flag `$75` to two. The playback used temporary HP and attack assistance in emulator memory during Kilroy, without editing the test save, event state or progression flags for the unlock.
- **Incomplete Orb negative control**. A separate headless run cleared `$EE` in emulator memory only. Map 419 remained accessible, but the switch route remained blocked and `$75` stayed zero. The recovery changes do not touch the Orb checks in event `$4A3` or the reward and unlock in `$4A4`.

The exact native SRAM replay used headless Mesen. Interactive Snes9x loading of the repaired `.001` cache is pending. The unchanged SRAM route is independently verified. The accepted Alpha 4.4 candidate at `61f29e0` contains `02c4d0e`; it required no gameplay or packaging change.

## Recovery files and Snes9x steps

All files are local to `.codex-build/alpha44-preparation/tairead-original`. Install the matching files under one basename in an isolated Snes9x save directory.

| File | SHA-256 |
| --- | --- |
| `EFEDC836053CE5D2-Hexas-Recovery.sfc` | `7028AA537B0195FEE0A632A374D1811AC68866F705565D937B5B3992E56A775B` |
| `EFEDC836053CE5D2-Hexas-Recovery.srm` | `8E9C826054E6172C76E6236C016EAFD7EAA4DEFA3856F032E5DBA7D026A4AA18` |
| `EFEDC836053CE5D2-Hexas-Recovery.001` | `3FAE96292DABE7D493278C2CC2D4C23418D6618EB92C6A7830D744F551922E09` |
| `EFEDC836053CE5D2-Hexas-Recovery.000` | Byte-identical to the original snapshot |

Use the ROM and SRAM first. Choose Continue on the fourth autosave slot. In the Dryad Seed room, center the party in the north passage and walk north into the cleared Hexas arena. Follow its central aisle north to the switch room, continue to the next encounter, and clear Kilroy to activate the Fortress.

To try the shorter snapshot route, load the matching `.001` in the patched ROM and walk north from the alcove. If using the unchanged `.000` instead, the original marker cache remains in memory. Exit south and re-enter from the Dryad room before attempting the north door, or use the verified native Continue route.

If a Snes9x trace is needed, open `Hexas-Snes9x-Trace.lua` after loading the desired state or Continue, then perform the walk. Stop it after the switch route, or after the blocked approach. The read-only script writes `Snes9x-Hexas-*.log` beside the recovery files.
