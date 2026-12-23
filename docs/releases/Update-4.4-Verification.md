# Update 4.4 verification

The Release build is made from the isolated Update 4.3 hotfix branch. Settings strings still use schema 1.49.

- Manual Snes9x verification confirmed the original enemy chest pays 100 GP. Targeted checks cover the full Gold Drop range, the reported debit case, reward banners and wallet saturation.
- Manual verification confirmed the Pandora pillar is removed and weapon charge digits are readable. The shared display checks cover Random, Swap and Plando, including the reported Red Dragon and Blue Dragon arena placements.
- All 15 manual Snes9x wall verification checks passed. Both walls in Snow Dragon’s arena preserve visibility, melee and retreat. The Northtown rooftop Glove check passed through the central eye, reward and original exit.
- Focused native-code checks cover Snow Dragon wall contact, projection and party priority and the rooftop Z-setter. The native Snow Dragon control ROM is byte-identical.
- Existing whole-seed boss resource limits remain in effect. The package excludes ROMs, saves, diagnostic fixtures and Update 5 development changes.

## Final targeted checks

- Axe Beak completed normally in both Snow Dragon's arena and Earth Palace via controller-driven damage in shortened diagnostic fights. The native rewards, flags and original exits were observed.
- Fresh Continue from the Snow Dragon post-victory autosave preserved the clear flag and rewards. The original approach entered cleared map 444 without respawning Axe Beak.
- Kilroy completed in the original Pandora seed, replayed from the supplied pre-entry native SRAM with diagnostic combat boosts. The native reward, progression flags and original exit were observed.
- The 14 manual Snes9x checks for repeated Spikey Tiger, Spring Beak and Boreal Face remain separately accepted. See the [verification tracker](../verification/README.md).
