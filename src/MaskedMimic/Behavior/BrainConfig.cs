using BepInEx.Configuration;

namespace MaskedMimic.Behavior
{
    internal static class BrainConfig
    {
        public static ConfigEntry<bool> Enabled;
        public static ConfigEntry<bool> WalkableOnly;
        public static ConfigEntry<float> WeightFollowGroup, WeightExplore, WeightApproachLone, WeightIdle;
        public static ConfigEntry<float> StateMinSeconds, StateMaxSeconds, GroupRadius, AvoidOriginalDistance;
        public static ConfigEntry<float> StareSeconds, StareDistance, StareAngle, FleeSpeed, FleeSeconds;
        public static ConfigEntry<float> AloneRadius, AloneAttackSeconds;
        public static ConfigEntry<float> RedisguiseChance, RetreatMinDistance, RetreatUnseenSeconds;
        public static ConfigEntry<float> PersonalityAggressive, PersonalityShy, PersonalityCurious;
        public static ConfigEntry<bool> MovementRecording;
        public static ConfigEntry<float> WeightLurk, LurkDistance;

        public static void Init(ConfigFile c)
        {
            const string s = "Behavior";
            Enabled = c.Bind(s, "Enabled", true, "Own behavior for mimics (acts like a real player until exposed). Host decides.");
            WalkableOnly = c.Bind(s, "WalkableAreasOnly", true, "Mimics only use the normal walkable nav mesh (no shortcuts over walls via jump links).");
            WeightFollowGroup = c.Bind(s, "WeightFollowGroup", 5f, "How likely the mimic follows a group of players.");
            WeightExplore = c.Bind(s, "WeightExplore", 3f, "How likely the mimic explores on its own.");
            WeightApproachLone = c.Bind(s, "WeightApproachLone", 2f, "How likely the mimic walks to a lone player.");
            WeightIdle = c.Bind(s, "WeightIdle", 1f, "How likely the mimic just stands around.");
            StateMinSeconds = c.Bind(s, "StateMinSeconds", 12f, "Minimum time before the mimic picks a new activity.");
            StateMaxSeconds = c.Bind(s, "StateMaxSeconds", 30f, "Maximum time before the mimic picks a new activity.");
            GroupRadius = c.Bind(s, "GroupRadius", 10f, "Players closer than this to each other count as a group.");
            AvoidOriginalDistance = c.Bind(s, "AvoidOriginalDistance", 20f, "The mimic keeps this distance (m) from the player it copies.");
            StareSeconds = c.Bind(s, "StareSeconds", 4f, "A player staring at the mimic this long exposes it.");
            StareDistance = c.Bind(s, "StareDistance", 10f, "Max distance (m) for staring to count.");
            StareAngle = c.Bind(s, "StareAngle", 10f, "Max angle (degrees) between view direction and mimic head for staring.");
            FleeSpeed = c.Bind(s, "FleeSpeed", 6.5f, "A nearby player running away faster than this (m/s) can expose the mimic.");
            FleeSeconds = c.Bind(s, "FleeSeconds", 1f, "How long a player must run away to expose the mimic.");
            AloneRadius = c.Bind(s, "AloneRadius", 20f, "Radius (m) used to check whether the mimic is alone with one player.");
            AloneAttackSeconds = c.Bind(s, "AloneAttackSeconds", 60f, "Exposed after being alone with one player this long (0 = off).");
            RedisguiseChance = c.Bind(s, "RedisguiseChancePercent", 25f, "When exposed: chance in percent to flee and disguise again instead of attacking.");
            RetreatMinDistance = c.Bind(s, "RetreatMinDistance", 30f, "Distance (m) from all players needed before disguising again.");
            RetreatUnseenSeconds = c.Bind(s, "RetreatUnseenSeconds", 10f, "Seconds nobody may see the mimic before it disguises again.");

            // Persönlichkeitsprofile (Weights für Verhaltensmodi)
            PersonalityAggressive = c.Bind(s, "PersonalityAggressive", 0.3f, "Weight for aggressive personality (higher approach lone, lower idle).");
            PersonalityShy = c.Bind(s, "PersonalityShy", 0.4f, "Weight for shy personality (higher explore, lower approach lone).");
            PersonalityCurious = c.Bind(s, "PersonalityCurious", 0.3f, "Weight for curious personality (balanced weights, longer explore).");

            // Bewegungsmuster-Aufzeichnung (Roadmap Schritt 6, Version 1)
            MovementRecording = c.Bind(s, "MovementRecording", true, "Record how the copied player moves (idle ratio, average speed) and adapt the mimic's behavior to it.");

            // Lurking-Verhalten (neu): Mimic bleibt in der Nähe, bewegt sich subtil
            WeightLurk = c.Bind(s, "WeightLurk", 2f, "How likely the mimic lurks near a player without following or approaching.");
            LurkDistance = c.Bind(s, "LurkDistance", 8f, "Distance (m) the mimic keeps while lurking near a player.");
        }
    }
}