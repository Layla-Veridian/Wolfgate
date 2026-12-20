# The ASF Esper lab

A room kit and a set of instruments for the ASF's Esper lab: a place to carry an Esper safely, measure them, train
them and run small "quantum" experiments with them. Everything is generic (any species), nothing names or reveals
Null, and nothing here makes an Esper stronger by itself. Built on GPT Astra's R6 art and Perception branch.

## Design rules

- **Quiet, not loud.** No HUD meters or numbers on screen. Instruments answer in words on examine and in popups
  shown only to the person using them.
- **Instruments read the same thresholds an Esper feels.** The survey fork and the cradles use
  `WGNoiseSystem.LoudnessAt` and the same Silent/Quiet/Murmur bands the draw uses, so a room that reads
  "quiet" on the fork is a room an Esper draws well in.
- **Power buys isolation, not powers.** A powered lab is quieter and more useful; an unpowered one still protects
  but does not help.
- **Quantum flavour comes from behaviour:** superposition that settles on observation, decoherence from noise,
  paired pads that always disagree, interference patterns in the art.

## Pieces

| Piece | ID | Power | Behaviour |
|---|---|---|---|
| Isolation chamber | `WGMeditationChamber` | 400 W | Holds one person. Closed: halves their felt Drift, powered or not, carried or docked. Anchored and powered: also shuts out ambient noise. Nothing can be cast from inside a closed chamber. Neutral blue interference pulse while isolating. |
| Neural scanning chair | `WGEsperMindScanner` | 300 W | An Esper who sits and holds Be Still for 60 s gets a research disk (`WGEsperScanRecord`) worth 1,500 + 250 per Hold of capacity: 1,750 latent to 3,000 at depth 4. 10 min between records per Esper. Breaking Still, standing up or losing power restarts the session. The halo sweeps for anyone seated, so it reveals nothing. |
| Noise survey fork | `WGEsperSurveyFork` | none | Anyone strikes it in hand: silent, quiet, murmuring or loud. Meter keeps the last reading. Belt slot. |
| Kinetic balance | `WGEsperKineticBalance` | none | Spins in the gripper's colour while someone holds it with Grip. |
| Superposition cradles | `WGEsperSuperpositionCradle` | 200 W each | Two anchored cradles on one grid within 12 tiles pair up. Seal one small item (Normal size or less, no mobs) in either, with both closed, powered and in a quiet room: both bells fill with light. Opening either settles the item there or in the twin at even odds. An Esper's Resonance (1 Hold, in sight within 6 tiles) on a cradle settles it there. Murmur or louder at either cradle, power loss or distance collapses it back where it was put. Examine shows a tally of where it was found. |
| Calibration coil | `WGFieldCalibrationCoil` | 250 W | Known magnetic source for Look while powered and anchored. |
| Reservoir bench, heat cell | `WGEsperThermalBench`, `WGEsperHeatSink` | none | Astra's Exchange targets. A gauge in five steps shows the stored heat. |
| Relay pads | `WGEsperRelayPad` | none | Astra's Pair targets. While paired, the two show opposite spins. |
| Handler mantle, temple band | `WGEsperMantle`, `WGEsperTempleBand` | none | Lab wear for Handlers, recolourable. |
| Room kit | `WGEsperLab*` | none | Ceramic, service grate, sensor and threshold floors; padded and observation walls; recessed window; Astra's terminal, puck and strip light. |

The chamber's Drift shelter is Astra's 50 %. Drift's own code gives 20 % asleep and 50 % asleep on a sheltered ship,
so the chamber matches a good night's sleep on a stabilised ship and does not stack into immunity.

## Hooks

- `WGFieldPerceptionSystem.Isolated(uid)`: inside a closed chamber that is silencing. `Listen()` uses it for ambient
  noise. `WGMeditationChamberComponent.SilenceNeedsPower` (default true) turns the power rule off for a mapped,
  always-on chamber.
- `WGEsperLabSystem` cancels `WGPsionicCastAttemptEvent` for anyone inside a closed chamber.
- Resonance tries `WGSuperpositionCradleSystem.Observe` before `Diagnose`.
- Scan records are ordinary `ResearchDisk`s, so the existing research console takes them.

## In-game test plan

Use Astra's playtest kit (`Tools/_WG/Psionics/Playtest`) or any dev server with an admin. Run `exec esper.cfg`
first, then `exec lab.cfg` (scanner, two cradles, fork, balance, wrench), `exec quiet.cfg`, `exec coil.cfg`,
`exec bench.cfg` and `exec pads.cfg`. Work in a lit, powered room; check the APC is on.

1. **Look.** Every piece shows its own sprite, not a placeholder. The chamber is two tiles tall and its door opens
   and closes. Lab floors are in the tile spawner (`WGEsperLab...`).
2. **Fork.** Strike it in hand in a quiet corridor, then next to a running machine or someone talking. The reading
   changes and the meter on the sprite follows. Another player sees only the sprite, not your popup.
3. **Chamber, unpowered.** Unanchored, close yourself in. Examine says the dock light is dark. Try any power: it
   fails with the chamber line. Felt Drift (admin panel) halves; ambient noise does not change.
4. **Chamber, powered.** Wrench it down, close yourself in. Examine from outside shows the lit dock; the door shows
   the blue ripple. Your draw now behaves as in silence. Cut the APC: the ripple stops and noise returns.
   Open the door from inside: you can always get out.
5. **Scanner.** As the Esper, buckle in and use Be Still. After about a minute a disk drops. Feed it to a research
   console and check the points (1,750 to 3,000 by Hold capacity). Sit again: the chair says the record is too
   recent. Stand up or break Still mid-session: it starts again. A non-Esper in the chair sees the halo sweep but gets nothing.
6. **Balance.** Grip it: it spins in your colour. Release it: it stops and goes back to pale blue.
7. **Cradles.** Unwrench one, move it a few tiles, wrench it back. Examine both: "paired". Put a small item in one
   and close both. Both bells fill. Open either: the item is in one of them. Repeat about ten times; the tally
   should be roughly even. Then seal it again and cast Resonance on the cradle you want: it lands there and costs
   one Hold. Seal it again and make noise nearby, cut power, or drag one cradle out of range: the light collapses
   and the item stays where you put it. Try a mob or a large item: it does not superpose.
8. **Coil.** Anchored with power, Look > Magnetic shows the rings. Cut power: they go.
9. **Bench, pads.** Astra's three-minute demo still works; the bench gauge drops with each Exchange; paired pads
   show opposite spins.
10. **Two clients.** A bystander never sees the Esper's popups from the chair, fork or cradles.

## Later

- **Esper ranks** (Kiki, 2026-12-20): Spark, Luminary, Radiant, Astral. ASF standing, not power depth. The wetsuits
  (Astra's R2: Sounding, Current, Mantle) dress the first three; the Mantle suit is named "Esper Mantle" in game.
  Riptide and Nacre are research unlocks outside the ladder.
- **Astral** is given only by admin selection: it needs a control in the Null director panel and a status shown on
  the HUD. Not built yet.

## Credits

- Astra (OpenAI Codex) for Kiki: chamber, scanning chair, balance, fork, mantle, band, room kit, terminal, puck,
  strip light (`Resources/Textures/_WG/Psionics/Equipment`, `Lab/instruments.rsi`, `Lab/Tiles`, `Lab/Walls`,
  `Lab/Windows`). CC-BY-SA-3.0, credited in each `meta.json`.
- Claude (Anthropic) for Kiki, in Astra's palette: reservoir, heat cell, relay pad, calibration coil, cradle, scan
  record, the chamber's interference pulse and the chair's paired motes, and the resonance, exchange, pair and esper
  icons. CC-BY-SA-3.0. Generators in `Tools/_WG/Psionics/Lab` (`lab_sprites.py`, `refine.py`) and
  `Tools/_WG/Psionics/gen_icons.py`.
