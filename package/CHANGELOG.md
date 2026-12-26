# Changelog

## 0.9.0
- Experimental local AI voice (off by default, needs a separate local AI server): mimics can speak with a cloned voice of the copied player, heard by all players.
- Opt-in voice recording: `Voice > RecordMyVoice` (default `No` in this release). A popup asks once if set to `Ask`.
- Default language of this release is English.

## 0.6.0
- New behavior system: mimics act like a teammate (follow groups, explore, approach lone players), get exposed by staring, hitting, fleeing players or being alone with one player, then hunt or flee and disguise again.
- Mimics only use the normal walkable nav mesh by default and cannot kill by touching while disguised.

## 0.5.2
- Monitor body cam is calmer and no longer clips into the ground.

## 0.5.0 / 0.5.1
- Spawned masked copy a real player (suit, MoreCompany cosmetics) and are listed on the ship monitor under that player's name.
- Selection of the copied player is configurable; dead players can be copied too.
- Monitor body cam of the mimic entry looks from head height.

## 0.4.1
- Fixed the wildly spinning direction indicator of masked enemies on the ship radar.

## 0.4.0
- Dead players' bodies can rise as a masked once no other living player is nearby (configurable chance and distance).

## 0.3.0
- Per-round spawn chances for masked enemies, inside and outside, on every moon.
- Host test key (default F9) to spawn a masked next to yourself.

## 0.2.0
- Masked enemies lose their mask and zombie arms.
- Nametags of all players are hidden (optionally shown again in orbit).

## 0.1.0
- Project skeleton.