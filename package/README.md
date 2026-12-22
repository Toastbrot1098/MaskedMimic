# MaskedMimic

Makes the **Masked** enemies behave and look much more like real players. This is an early version of a bigger project (local AI voices and smarter mimics are planned), so expect rough edges.

**Install this mod on all players.** Spawning is controlled by the host; the visual changes are applied on every client.

## Features
- **No mask, no zombie arms** - masked enemies lose their mask (and glowing eyes) and keep their arms down.
- **Hidden nametags** - nametags of ALL players are hidden, so you cannot tell players and mimics apart by name. Optionally shown again while everyone is in orbit.
- **Stable radar dot** - fixes the direction indicator of masked enemies that spins wildly on the ship radar (also happens in vanilla).
- **Spawns on every moon** - per-round chance (in percent) for a masked to spawn inside and/or outside, on any moon and any interior.
- **Bodies can rise (experimental)** - when a player dies, their body can rise as a masked copy once no other living player is nearby.
- **Host test key** - the host can spawn a masked in front of them with a key (default F9) during a round.

## Config
Everything can be changed in `BepInEx/config/com.lopix.maskedmimic.cfg` (or with a config editor such as LethalConfig once the entries are loaded):

| Section | Entry | Default |
|---|---|---|
| Appearance | HideMask, HideZombieArms, StabilizeRadarDot | true |
| Nametags | HideNametags, ShowNametagsInOrbit | true |
| Spawning | ChanceIndoor / ChanceOutdoor (percent per round) | 5 / 0 |
| Spawning | DelayMinSeconds / DelayMaxSeconds after landing | 20 / 180 |
| Corpse | CorpseBecomesMasked, Chance (percent), NearbyRadius (m) | true, 25, 20 |
| Debug | SpawnKeyEnabled, SpawnKey | true, F9 |

Spawn and corpse settings are read from the **host's** config.

## Known issues / not yet done
- Masked movement and animations are still vanilla and can look odd without the mask.
- Masked are not yet listed on the ship monitor, and modded suits/cosmetics (MoreSuits, MoreCompany) are not copied yet.
- Voice cloning is not part of this version.
- The corpse feature has had very little testing.

Feedback and bug reports are welcome.