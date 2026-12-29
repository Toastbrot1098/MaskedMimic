# MaskedMimic

Makes the **Masked** enemies behave and look much more like real players. This is an early version of a bigger project, so expect rough edges and please report bugs.

**Install this mod on all players.** Spawning and behavior are controlled by the host; the visual changes are applied on every client.

Source code (MIT license): https://github.com/Toastbrot1098/MaskedMimic

## Features
- **No mask, no zombie arms** - masked enemies lose their mask (and glowing eyes) and keep their arms down.
- **They copy a real player** - a spawned masked takes the suit and cosmetics of a player (works with MoreCompany cosmetics and MoreSuits) and shows up on the ship monitor with that player's name, so you cannot tell which entry is the real one.
- **Acts like a teammate** - until exposed, the mimic follows groups, explores, walks to lone players and stands around. It stays away from the player it copies and cannot kill by touching.
- **Exposed by behavior** - staring at it for a few seconds, hitting it, running away from it, or being alone with it for too long makes it drop the act. Then it either hunts and kills (default) or, with a chance, flees and disguises itself again as another player.
- **Hidden nametags** - nametags of ALL players are hidden. Optionally shown again while everyone is in orbit.
- **Stable radar dot and body cam** - fixes the wildly spinning direction indicator of masked enemies and gives the mimic's monitor body cam a calm view.
- **Spawns on every moon** - per-round chance (in percent) for a masked to spawn inside and/or outside, on any moon and any interior.
- **Bodies can rise (experimental)** - a dead player's body can rise as a masked copy once no other living player is nearby.
- **Host test key** - the host can spawn a masked in front of them (default F9) during a round.

## What this mod does NOT do
- It does not access your microphone, record audio or use any AI service.
- It does not open internet connections or start other programs.
- It does not read or write files outside its own config file.
- It only uses the game's existing multiplayer connection to keep the mimics in sync between players.

## Config
Everything can be changed in `BepInEx/config/com.lopix.maskedmimic.cfg`. Spawn, mimic, corpse and behavior settings are read from the **host's** config.

| Section | Entry | Default |
|---|---|---|
| Appearance | HideMask, HideZombieArms, StabilizeRadarDot | true |
| Nametags | HideNametags, ShowNametagsInOrbit | true |
| Spawning | ChanceIndoor / ChanceOutdoor (percent per round) | 5 / 0 |
| Spawning | DelayMinSeconds / DelayMaxSeconds after landing | 20 / 180 |
| Mimic | CopyPlayers, Selection (NotNearby / Random), NotNearbyDistance, IncludeDeadPlayers, FixMonitorBodycam | true, NotNearby, 25, true, true |
| Behavior | Enabled, WalkableAreasOnly, activity weights, StareSeconds, FleeSpeed, AloneAttackSeconds, RedisguiseChancePercent, PersonalityAggressive/Shy/Curious, MovementRecording, WeightLurk, LurkDistance, ... | see config file |
| Corpse | CorpseBecomesMasked, Chance (percent), NearbyRadius (m) | true, 25, 20 |
| Debug | SpawnKeyEnabled, SpawnKey | true, F9 |

## Known issues / not yet done
- The behavior system is new and lightly tested. Turn off `Behavior > Enabled` to get plain copying without the custom behavior.
- Ladders are not supported yet; the mimic cannot reach areas that need a ladder.
- Modded cosmetics/suits other than MoreCompany and MoreSuits are not copied yet.
- The corpse feature has had very little testing.

Feedback and bug reports are welcome.