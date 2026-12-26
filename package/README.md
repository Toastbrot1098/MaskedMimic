# MaskedMimic

Makes the **Masked** enemies behave and look much more like real players. This is an early version of a bigger project, so expect rough edges and please report bugs.

**Install this mod on all players.** Spawning and behavior are controlled by the host; the visual changes are applied on every client.

## Features
- **No mask, no zombie arms** - masked enemies lose their mask (and glowing eyes) and keep their arms down.
- **They copy a real player** - a spawned masked takes the suit and cosmetics of a player (works with MoreCompany cosmetics and MoreSuits) and shows up on the ship monitor with that player's name, so you cannot tell which entry is the real one.
- **Acts like a teammate** - until exposed, the mimic follows groups, explores, walks to lone players and stands around. It stays away from the player it copies and cannot kill by touching.
- **Exposed by behavior** - staring at it for a few seconds, hitting it, running away from it, or being alone with it for too long makes it drop the act. Then it either hunts and kills (default) or, with a chance, flees and disguises itself again as another player.
- **Hidden nametags** - nametags of ALL players are hidden. Optionally shown again while everyone is in orbit.
- **Stable radar dot and body cam** - fixes the wildly spinning direction indicator of masked enemies and gives the mimic's monitor body cam a calm view.
- **Spawns on every moon** - per-round chance (in percent) for a masked to spawn inside and/or outside, on any moon and any interior.
- **Bodies can rise (experimental)** - a dead player's body can rise as a masked copy once no other living player is nearby.
- **Host test keys** - the host can spawn a masked in front of them (default F9) during a round.

## Experimental: local AI voice (off by default)
Mimics can talk in a cloned version of the copied player's voice. This needs a **separate local AI server** on the host's computer (speech recognition, a small chat model and a voice cloning model, all running locally, nothing is sent to the internet). The server package is **not published yet**, so these features are switched off and do nothing unless you set them up yourself:
- `Voice > Enabled` (host) turns the features on. `Voice > ServerPath` points to the AI server folder.
- Recording your own voice is **opt-in**: `Voice > RecordMyVoice` is `No` by default. Set it to `Ask` to get a popup, or `Yes` to allow it. Only short clips of what you say in voice chat (not muted) are sent to the host, and only the host's computer processes them.
- The language of mimic speech is set with `Voice > Language` (default `en`).

## Config
Everything can be changed in `BepInEx/config/com.lopix.maskedmimic.cfg`. Spawn, mimic, corpse, behavior and voice settings are read from the **host's** config.

| Section | Entry | Default |
|---|---|---|
| Appearance | HideMask, HideZombieArms, StabilizeRadarDot | true |
| Nametags | HideNametags, ShowNametagsInOrbit | true |
| Spawning | ChanceIndoor / ChanceOutdoor (percent per round) | 5 / 0 |
| Spawning | DelayMinSeconds / DelayMaxSeconds after landing | 20 / 180 |
| Mimic | CopyPlayers, Selection (NotNearby / Random), NotNearbyDistance, IncludeDeadPlayers, FixMonitorBodycam | true, NotNearby, 25, true, true |
| Behavior | Enabled, WalkableAreasOnly, activity weights, StareSeconds, FleeSpeed, AloneAttackSeconds, RedisguiseChancePercent, ... | see config file |
| Corpse | CorpseBecomesMasked, Chance (percent), NearbyRadius (m) | true, 25, 20 |
| Voice | Enabled, ServerPath, Backend, Language, RecordMyVoice | false, empty, xtts, en, No |
| Debug | SpawnKeyEnabled, SpawnKey | true, F9 |

## Known issues / not yet done
- The behavior system is new and lightly tested. Turn off `Behavior > Enabled` to get plain copying without the custom behavior.
- Ladders are not supported yet; the mimic cannot reach areas that need a ladder.
- Modded cosmetics/suits other than MoreCompany and MoreSuits are not copied yet.
- The corpse feature and the voice features have had very little testing.

Feedback and bug reports are welcome.