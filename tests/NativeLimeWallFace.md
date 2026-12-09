# Wall Face in native Lime: completion checkpoint

Production is enabled in Random and Plando after full manual acceptance (1267 allowed, 177 blocked at integration). Existing scenery, collision, contact, eye targets and multipart initialization are unchanged. The parent at E600 owns event544 and both native eye helpers at E800/EA00.

The old fixture writes eye HP0 and eventually parent HP0 without asserting the native E990/EB90 terminal flags. Native parent AI reads those flags, rather than HP alone. The parent/eye state machines and terminal gate are byte-identical to stock and the accepted Dread Stage B reference. No actual gameplay completion bug has been demonstrated.

A bounded Mesen run lowered positive HP to1 and used real weapon hits for every final death. Both eye terminal flags, the body death states and native544 completed. Lime clear flag38 became6, the party returned to Shade375, and native547 cleared re-entry stayed in Shade. This is debug-assisted lifecycle verification, not full manual combat acceptance. No completion event was injected.

The accepted manual fixture adds only the established diagnostic profile and reachable northern Pandora guide. The guide uses native547, preserving the cleared-state route. Pick up the Sword, speak to that guide, and fight normally. Confirm the location Orb, Shade return/check, cleared route, save/reset Continue and normal pre-victory Game Over. The user subsequently passed every listed check with the recorded manual ROM.

`tests/NativeLimeWallFace.Tests.ps1 -AssemblyPath <exe>` checks native binding, destination events/doors, combat/cleared scenery/collision, deterministic Random/Plando generation and coexistence. Add `-OutputRom <new-path>` to reproduce the diagnostic without overwriting an existing file. Production generation uses the same accepted implementation without a diagnostic pilot. Exact ROM/hash, source parity and runtime log hashes are in NativeLimeWallFaceEvidence.json.
