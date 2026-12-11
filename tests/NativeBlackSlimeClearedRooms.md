# Native black slime encounters with native cleared-map reloads

Automated production acceptance, 2026-12-11. No new manual passes are claimed.

| Destination | Species admitted | Native entrance | Native clear threshold |
|---|---|---|---|
| Blue Spike, map 111 | Lime Slime / Dread Slime | door 124 (hex), raw entrances | flag 37 >= 2 (hex flag) |
| Gorgon Bull, map 119 | Lime Slime / Dread Slime | door 125 (hex), raw entrances | flag 37 >= 5 (hex flag) |

The original destination combat map, pieces, primary collision, camera and
death event remain owned by that destination. Native Mode-7 combat reuses the
accepted black-arena initialization, authentic species AI/growth and six
helpers. Each reviewed room contains one native object, so seven enemy slots
are needed. No combat arena is copied or redirected.

These native death scripts reload their own map after awarding the Orb. A
cleared-room loader selects the original eight-byte header and an original
object-list snapshot with only the defeated boss hidden. The original C8
object table is unchanged; bounded expanded-ROM data uses the native loader's
banked pointer. Unreviewed multi-object snapshots are rejected before allocation.
The existing neutral *reward* staging transition remains unchanged. It is not
a combat redirect. Raw entrances are represented by doors and an empty event
list, never event -1.

The exact native reward/progression/return tail is retained behind the existing
clear guard. The two locations share vanilla flag 37's ordered palace
progression; they do not receive invented independent quest flags. Observed
post-event values 4 and 7 are native subsequent progression steps.

Evidence in `.codex-build/wall-slime-followup-20261211/`:

- `production-final-tests.log`: four production Random/Plando cases; native
  resources, actor ownership/capacity, exact death-event tails, walkable approach
  floor, primary combat collision, both cleared collision planes, camera,
  original cleared headers, deterministic mixed-resource construction and
  safe rejection of unreviewed object/repeat configurations.
- `menu-111.log`: all three physical party members use the fullscreen weapon
  status screen and return to continued combat; 1,917 native Mode-7 updates,
  773 primary collision probes, zero foreground probes, natural boss damage.
- `combat-111.log`, `combat-119.log`: ordinary weapon damage before any enemy
  HP adjustment, then positive HP=1 acceleration and an ordinary final hit.
  Native death/completion reaches the original cleared arena without a parent.
  This acceleration is disclosed and is not a manual combat acceptance.
- `exit-save-111.log`: cleared native re-entry; original native exit door 2A1
  to map 118; actual soft reset/Continue retains flag 37=4. Door dispatch is
  test-assisted. No autosave was invented inside the boss arena: the original
  boss-room exclusion remains in force until the normal exit.
- `random-original.log`, `random-a.log`, `random-b.log`: ordinary restrictive
  Random generation, including the previously failing palette-packing seed.

Acceptance basis: the manually accepted native black-arena implementation and
native slime species behavior, plus focused automated destination equivalence
and actual-emulator combat/menu/completion evidence. No global collision,
weapon, sprite-priority, EXP, selector weights or repeat protections change.

The four new admissions raise production from 1,397/47 to 1,401 allowed/43
blocked: 1,345 direct substitutions, 38 identities and the same 18 redirects.

The separate early in-place aftermath prototypes and Ice Palace Wall Face
correction remain gated and are excluded from this production projection.
