using System.Collections.Generic;
using System.Linq;
using GameNetcodeStuff;
using HarmonyLib;
using MaskedMimic.Mimicry;
using UnityEngine;
using UnityEngine.AI;

namespace MaskedMimic.Behavior
{
    internal enum BrainMode { Camouflage, Exposed, Retreating }
    internal enum CamoState { Idle, FollowGroup, Explore, ApproachLone, Lurk }
    internal enum PersonalityProfile { Aggressive, Shy, Curious, Balanced }

    // Nur Host. Steuert einen kopierenden Masked wie einen echten Spieler, bis er auffliegt.
    internal class MimicBrain : MonoBehaviour
    {
        public BrainMode Mode { get; private set; } = BrainMode.Camouflage;
        public PersonalityProfile Profile { get; private set; } = PersonalityProfile.Balanced;

        private MaskedPlayerEnemy masked;
        private MimicMarker marker;
        private CamoState state = CamoState.Idle;
        private float stateEnd;
        private Vector3 goal;
        private bool hasGoal;
        private PlayerControllerB followTarget;
        private float lastTick;
        private float aloneTimer;
        private float unseenTimer;
        private float lastEntranceUse;
        private bool running;
        private Vector3 lastGo;
        private NavMeshPath path;
        private readonly Dictionary<PlayerControllerB, float> stare = new Dictionary<PlayerControllerB, float>();
        private readonly Dictionary<PlayerControllerB, float> flee = new Dictionary<PlayerControllerB, float>();
        private readonly Dictionary<PlayerControllerB, Vector3> lastPos = new Dictionary<PlayerControllerB, Vector3>();
        private readonly MovementStyle style = new MovementStyle();

        public void Init(MaskedPlayerEnemy owner)
        {
            masked = owner;
            marker = masked.GetComponent<MimicMarker>();
            lastTick = Time.time;
            stateEnd = Time.time + Random.Range(3f, 8f);

            // Wähle Persönlichkeitsprofil basierend auf Config-Weights
            SelectPersonalityProfile();

            if (BrainConfig.WalkableOnly.Value && masked.agent != null)
            {
                int walkable = NavMesh.GetAreaFromName("Walkable");
                Plugin.Log.LogInfo($"Brain: agent.areaMask={masked.agent.areaMask}, Walkable-Area={walkable}");
                if (walkable >= 0)
                    masked.agent.areaMask = 1 << walkable;
            }

            Plugin.Log.LogInfo($"Brain aktiv: Mimic verhaelt sich wie ein Spieler (Profil: {Profile}).");
        }

        private void SelectPersonalityProfile()
        {
            float wAggressive = BrainConfig.PersonalityAggressive.Value;
            float wShy = BrainConfig.PersonalityShy.Value;
            float wCurious = BrainConfig.PersonalityCurious.Value;
            float total = wAggressive + wShy + wCurious;

            if (total <= 0f)
            {
                Profile = PersonalityProfile.Balanced;
                return;
            }

            float roll = Random.Range(0f, total);
            if (roll < wAggressive)
                Profile = PersonalityProfile.Aggressive;
            else if (roll < wAggressive + wShy)
                Profile = PersonalityProfile.Shy;
            else
                Profile = PersonalityProfile.Curious;
        }

        // Wird statt der Vanilla-KI aufgerufen (Tarnphase und Rueckzug).
        public void Tick()
        {
            if (masked == null || masked.isEnemyDead || masked.inSpecialAnimation) return;

            float now = Time.time;
            float dt = Mathf.Max(0.01f, now - lastTick);
            lastTick = now;

            var players = Targets();
            if (Mode == BrainMode.Camouflage)
            {
                CheckExposure(players, dt);
                if (Mode == BrainMode.Camouflage)
                    TickCamouflage(players, now);
            }
            else if (Mode == BrainMode.Retreating)
            {
                TickRetreat(players, dt);
            }

            masked.SyncPositionToClients();
        }

        public void Expose(PlayerControllerB by, string reason)
        {
            if (Mode != BrainMode.Camouflage || masked == null) return;

            Plugin.Log.LogInfo($"Mimic aufgeflogen ({reason}) durch {(by != null ? by.playerUsername : "?")}.");
            Stop();
            hasGoal = false;

            if (Random.Range(0f, 100f) < BrainConfig.RedisguiseChance.Value)
            {
                Mode = BrainMode.Retreating;
                unseenTimer = 0f;
                Plugin.Log.LogInfo("Mimic zieht sich zurueck, um sich neu zu tarnen.");
            }
            else
            {
                Mode = BrainMode.Exposed;
                SetRunning(false);
                masked.SwitchToBehaviourState(1);
                if (by != null) masked.SetMovingTowardsTargetPlayer(by);
            }
        }

        // ---------- Tarnphase ----------

        // Cache für Performance-Optimierung
        private List<PlayerControllerB> cachedTargets;
        private float cacheLastUpdate;
        private const float CacheDuration = 0.5f; // Cache für 0.5 Sekunden gültig

        private IEnumerable<PlayerControllerB> Targets()
        {
            float now = Time.time;

            // Cache verwenden wenn noch gültig
            if (cachedTargets != null && (now - cacheLastUpdate) < CacheDuration)
            {
                return cachedTargets;
            }

            // Cache aktualisieren
            cachedTargets = StartOfRound.Instance.allPlayerScripts
                .Where(p => p != null && p.isPlayerControlled && !p.isPlayerDead && !p.isInHangarShipRoom)
                .ToList();
            cacheLastUpdate = now;

            return cachedTargets;
        }

        private PlayerControllerB Original()
        {
            var o = marker != null ? marker.Target : null;
            return o != null && o.isPlayerControlled && !o.isPlayerDead ? o : null;
        }

        private Vector3 HeadPosition() => masked.transform.position + Vector3.up * 1.6f;

        private void TickCamouflage(IEnumerable<PlayerControllerB> all, float now)
        {
            var original = Original();
            var candidates = all.Where(p => p != original).ToList();

            // Bewegungsmuster des kopierten Spielers aufzeichnen (Schritt 6 v1)
            if (BrainConfig.MovementRecording.Value)
            {
                var sample = original != null ? original : all.OrderBy(p => Vector3.Distance(p.transform.position, masked.transform.position)).FirstOrDefault();
                style.Sample(sample, now);
            }

            // Nicht in der Naehe des Originals herumstehen.
            if (original != null && Vector3.Distance(original.transform.position, masked.transform.position) < BrainConfig.AvoidOriginalDistance.Value
                && state != CamoState.Explore)
            {
                state = CamoState.Explore;
                hasGoal = false;
                stateEnd = now + Random.Range(8f, 15f);
            }

            if (now >= stateEnd || (IsFollowState() && !TargetValid(followTarget)))
                ChooseState(candidates, now);

            switch (state)
            {
                case CamoState.Idle:
                    Stop();
                    SetRunning(false);
                    break;
                case CamoState.FollowGroup:
                    MoveNear(followTarget, 5f);
                    break;
                case CamoState.ApproachLone:
                    MoveNear(followTarget, 2.5f);
                    break;
                case CamoState.Lurk:
                    Lurk(followTarget, now);
                    break;
                case CamoState.Explore:
                    Explore(original, now);
                    break;
            }
        }

        private bool IsFollowState() => state == CamoState.FollowGroup || state == CamoState.ApproachLone || state == CamoState.Lurk;

        private bool TargetValid(PlayerControllerB p) => p != null && p.isPlayerControlled && !p.isPlayerDead && !p.isInHangarShipRoom;

        private void ChooseState(List<PlayerControllerB> candidates, float now)
        {
            followTarget = null;
            hasGoal = false;

            var group = BestGroup(candidates);
            var lone = candidates.Where(p => !StartOfRound.Instance.allPlayerScripts.Any(o => o != null && o != p && o.isPlayerControlled && !o.isPlayerDead
                                                && Vector3.Distance(o.transform.position, p.transform.position) < 15f))
                                 .OrderBy(p => Vector3.Distance(p.transform.position, masked.transform.position)).FirstOrDefault();

            // Basis-Weights aus Config
            float wFollow = group != null ? BrainConfig.WeightFollowGroup.Value : 0f;
            float wApproach = lone != null ? BrainConfig.WeightApproachLone.Value : 0f;
            float wExplore = BrainConfig.WeightExplore.Value;
            float wIdle = BrainConfig.WeightIdle.Value;

            // Lurk-Ziel (neu): der naechste Spieler in Lurk-Reichweite, sonst kein Lurk
            var nearest = candidates
                .OrderBy(p => Vector3.Distance(p.transform.position, masked.transform.position))
                .FirstOrDefault();
            float wLurk = 0f;
            PlayerControllerB lurkTarget = null;
            if (nearest != null && Vector3.Distance(nearest.transform.position, masked.transform.position) <= BrainConfig.LurkDistance.Value * 2.5f)
            {
                wLurk = BrainConfig.WeightLurk.Value;
                lurkTarget = nearest;
            }

            // Bewegungsmuster-Anpassung (Schritt 6 v1): fauler kopierter Spieler => faulerer Mimic
            if (style.HasData)
                wIdle *= 1f + style.IdleRatio;

            // Anpassen basierend auf Persönlichkeitsprofil
            switch (Profile)
            {
                case PersonalityProfile.Aggressive:
                    // Aggressive: Higher approach lone, lower idle, kaum Lurken
                    wApproach *= 1.5f;
                    wIdle *= 0.5f;
                    wLurk *= 0.5f;
                    break;
                case PersonalityProfile.Shy:
                    // Shy: Higher explore, lower approach lone, seltener lauern
                    wExplore *= 1.5f;
                    wApproach *= 0.5f;
                    wLurk *= 0.75f;
                    break;
                case PersonalityProfile.Curious:
                    // Curious: Balanced weights, longer explore duration, mag lauern
                    wFollow *= 1.2f;
                    wApproach *= 1.2f;
                    wExplore *= 1.2f;
                    wLurk *= 1.2f;
                    break;
                case PersonalityProfile.Balanced:
                default:
                    // Balanced: Default weights (no adjustment)
                    break;
            }

            float total = wFollow + wApproach + wLurk + wExplore + wIdle;
            float roll = Random.Range(0f, Mathf.Max(total, 0.0001f));

            if (roll < wFollow)
            {
                state = CamoState.FollowGroup;
                followTarget = group;
            }
            else if (roll < wFollow + wApproach)
            {
                state = CamoState.ApproachLone;
                followTarget = lone;
            }
            else if (roll < wFollow + wApproach + wLurk)
            {
                state = CamoState.Lurk;
                followTarget = lurkTarget;
            }
            else if (roll < wFollow + wApproach + wLurk + wExplore)
            {
                state = CamoState.Explore;
            }
            else
            {
                state = CamoState.Idle;
            }

            float duration = state == CamoState.Idle
                ? Random.Range(3f, 8f)
                : Random.Range(BrainConfig.StateMinSeconds.Value, Mathf.Max(BrainConfig.StateMinSeconds.Value, BrainConfig.StateMaxSeconds.Value));

            // Curious-Profil: Länger explore
            if (Profile == PersonalityProfile.Curious && state == CamoState.Explore)
                duration *= 1.5f;

            stateEnd = now + duration;
            string styleInfo = style.HasData ? $" [Stil: Idle {style.IdleRatio:P0}, Ø {style.AvgSpeed:0.0} m/s]" : "";
            Plugin.Log.LogInfo($"Mimic-Zustand: {state} ({duration:0}s) [Profil: {Profile}]{styleInfo}");
        }

        // Liefert den naechsten Spieler der groessten nahen Gruppe (mind. 2 Spieler).
        private PlayerControllerB BestGroup(List<PlayerControllerB> candidates)
        {
            float radius = BrainConfig.GroupRadius.Value;
            PlayerControllerB best = null;
            float bestDistance = float.MaxValue;
            foreach (var p in candidates)
            {
                int members = candidates.Count(o => Vector3.Distance(o.transform.position, p.transform.position) < radius);
                if (members < 2) continue;
                float d = Vector3.Distance(p.transform.position, masked.transform.position);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = p;
                }
            }
            return best;
        }

        private void MoveNear(PlayerControllerB target, float standoff)
        {
            if (!TargetValid(target)) return;

            bool sameRegion = target.isInsideFactory == !masked.isOutside;
            if (!sameRegion)
            {
                SetRunning(false);
                GoToEntrance();
                return;
            }

            Vector3 targetPos = target.transform.position;
            Vector3 flat = masked.transform.position - targetPos;
            flat.y = 0f;
            float distance = flat.magnitude;

            if (distance <= standoff + 1.5f)
            {
                Stop();
                SetRunning(false);
                return;
            }

            SetRunning(distance > 14f);
            Vector3 spot = targetPos + flat.normalized * standoff;
            if (!Go(spot))
                Go(targetPos);
        }

        // Lurk (neu, Roadmap Schritt 6): bleibt in der Naehe eines Spielers,
        // bewegt sich unauffällig (kein Laufen, gelegentliches Umpositionieren),
        // ohne ihn zu folgen oder zu nah zu kommen.
        private float nextLurkMove;

        private void Lurk(PlayerControllerB target, float now)
        {
            if (!TargetValid(target))
            {
                state = CamoState.Idle;
                stateEnd = now + Random.Range(3f, 8f);
                return;
            }

            SetRunning(false); // beim Lurken niemals rennen

            Vector3 targetPos = target.transform.position;
            Vector3 flat = masked.transform.position - targetPos;
            flat.y = 0f;
            float distance = flat.magnitude;
            float keep = BrainConfig.LurkDistance.Value;

            // Zu weit weg: langsam zum Spieler wandern
            if (distance > keep * 1.6f)
            {
                Go(targetPos);
                return;
            }

            // Zu nah: subtil ein bisschen zurueckweichen
            if (distance < keep * 0.5f)
            {
                Go(targetPos + flat.normalized * keep);
                return;
            }

            // In der Lurk-Zone: nur alle paar Sekunden neu entscheiden, damit ein
            // begonnener Weg zu Ende gelaufen wird (sonst zuckt der Mimic).
            // Fauler kopierter Spieler => fauler Lurker.
            if (now < nextLurkMove) return;
            bool lazy = style.HasData && style.IdleRatio > 0.5f;
            nextLurkMove = now + (lazy ? Random.Range(5f, 10f) : Random.Range(3f, 7f));

            if (Random.Range(0f, 100f) < (lazy ? 25f : 40f))
            {
                Vector3 side = Quaternion.Euler(0f, Random.Range(-60f, 60f), 0f) * flat.normalized;
                Go(targetPos + side * keep);
            }
            else
            {
                Stop();
            }
        }

        private void Explore(PlayerControllerB original, float now)
        {
            SetRunning(false);
            if (hasGoal && Vector3.Distance(Flat(masked.transform.position), Flat(goal)) < 2f)
            {
                state = CamoState.Idle;
                stateEnd = now + Random.Range(3f, 8f);
                hasGoal = false;
                return;
            }

            if (!hasGoal)
            {
                for (int i = 0; i < 8 && !hasGoal; i++)
                {
                    var candidate = RoundManager.Instance.GetRandomNavMeshPositionInRadius(masked.transform.position, 35f);
                    if (original != null && Vector3.Distance(candidate, original.transform.position) < BrainConfig.AvoidOriginalDistance.Value)
                        continue;
                    if (PathComplete(candidate))
                    {
                        goal = candidate;
                        hasGoal = true;
                    }
                }

                if (!hasGoal)
                {
                    state = CamoState.Idle;
                    stateEnd = now + 3f;
                    return;
                }
            }

            Go(goal);
        }

        private void GoToEntrance()
        {
            Vector3 door = RoundManager.FindMainEntrancePosition(false, masked.isOutside);
            if (Vector3.Distance(Flat(masked.transform.position), Flat(door)) < 2.5f)
            {
                if (Time.time - lastEntranceUse < 4f) return;
                lastEntranceUse = Time.time;
                Vector3 target = RoundManager.FindMainEntrancePosition(true, !masked.isOutside);

                try
                {
                    Traverse.Create(masked).Method("TeleportMaskedEnemyAndSync", target, !masked.isOutside).GetValue();
                }
                catch (System.Exception e)
                {
                    Plugin.Log.LogError($"Fehler beim Teleport zur Entrance: {e.Message}");
                    // Fallback: Versuche normalen Weg zum Eingang
                    Go(door);
                }
            }
            else
            {
                Go(door);
            }
        }

        // ---------- Erkennung ----------

        private void CheckExposure(IEnumerable<PlayerControllerB> players, float dt)
        {
            var list = players.ToList();
            Vector3 head = HeadPosition();
            int nearCount = 0;
            PlayerControllerB lastNear = null;

            foreach (var p in list)
            {
                // Anstarren
                var cam = p.gameplayCamera != null ? p.gameplayCamera.transform : null;
                if (cam != null)
                {
                    Vector3 toHead = head - cam.position;
                    bool looking = toHead.magnitude < BrainConfig.StareDistance.Value
                                   && Vector3.Angle(cam.forward, toHead) < BrainConfig.StareAngle.Value
                                   && !Physics.Linecast(cam.position, head, StartOfRound.Instance.collidersAndRoomMaskAndDefault, QueryTriggerInteraction.Ignore);
                    stare[p] = looking ? (stare.TryGetValue(p, out var s) ? s : 0f) + dt : 0f;
                    if (stare[p] >= BrainConfig.StareSeconds.Value)
                    {
                        Expose(p, "angestarrt");
                        return;
                    }
                }

                // Wegrennen
                Vector3 pos = p.transform.position;
                if (lastPos.TryGetValue(p, out var previous))
                {
                    Vector3 velocity = (pos - previous) / dt;
                    Vector3 away = pos - masked.transform.position;
                    bool fleeing = away.magnitude < 12f && velocity.magnitude > BrainConfig.FleeSpeed.Value
                                   && Vector3.Dot(velocity.normalized, away.normalized) > 0.6f;
                    flee[p] = fleeing ? (flee.TryGetValue(p, out var f) ? f : 0f) + dt : 0f;
                    if (flee[p] >= BrainConfig.FleeSeconds.Value)
                    {
                        Expose(p, "weggerannt");
                        return;
                    }
                }
                lastPos[p] = pos;

                if (Vector3.Distance(pos, masked.transform.position) < BrainConfig.AloneRadius.Value)
                {
                    nearCount++;
                    lastNear = p;
                }
            }

            // Mit genau einem Spieler allein
            if (BrainConfig.AloneAttackSeconds.Value > 0f && nearCount == 1 && lastNear != null)
            {
                aloneTimer += dt;
                if (aloneTimer >= BrainConfig.AloneAttackSeconds.Value)
                {
                    Expose(lastNear, "allein mit einem Spieler");
                    aloneTimer = 0f;
                }
            }
            else
            {
                aloneTimer = 0f;
            }
        }

        // ---------- Rueckzug und neu tarnen ----------

        private void TickRetreat(IEnumerable<PlayerControllerB> players, float dt)
        {
            var list = players.ToList();
            SetRunning(true);

            if (!hasGoal || Vector3.Distance(Flat(masked.transform.position), Flat(goal)) < 3f)
            {
                float bestScore = -1f;
                for (int i = 0; i < 10; i++)
                {
                    var candidate = RoundManager.Instance.GetRandomNavMeshPositionInRadius(masked.transform.position, 40f);
                    if (!PathComplete(candidate)) continue;
                    float minDist = list.Count == 0 ? 100f : list.Min(p => Vector3.Distance(p.transform.position, candidate));
                    if (minDist > bestScore)
                    {
                        bestScore = minDist;
                        goal = candidate;
                        hasGoal = true;
                    }
                }
            }

            if (hasGoal)
                Go(goal);

            bool seen = list.Any(CanSeeMimic);
            unseenTimer = seen ? 0f : unseenTimer + dt;
            float nearest = list.Count == 0 ? 999f : list.Min(p => Vector3.Distance(p.transform.position, masked.transform.position));

            if (nearest >= BrainConfig.RetreatMinDistance.Value && unseenTimer >= BrainConfig.RetreatUnseenSeconds.Value)
                Redisguise();
        }

        private bool CanSeeMimic(PlayerControllerB p)
        {
            var cam = p.gameplayCamera != null ? p.gameplayCamera.transform : null;
            if (cam == null) return false;
            Vector3 toHead = HeadPosition() - cam.position;
            return toHead.magnitude < 50f && Vector3.Angle(cam.forward, toHead) < 70f
                   && !Physics.Linecast(cam.position, HeadPosition(), StartOfRound.Instance.collidersAndRoomMaskAndDefault, QueryTriggerInteraction.Ignore);
        }

        private void Redisguise()
        {
            var target = MimicSelector.Pick(masked.transform.position);
            Plugin.Log.LogInfo("Mimic tarnt sich neu.");

            Mode = BrainMode.Camouflage;
            SetRunning(false);
            Stop();
            masked.SwitchToBehaviourState(0);
            state = CamoState.Idle;
            stateEnd = Time.time + 3f;
            hasGoal = false;
            aloneTimer = 0f;
            CleanupPlayerDictionaries();

            if (target != null)
            {
                MimicNetwork.Reassign(masked, target);
                marker = masked.GetComponent<MimicMarker>();
            }
        }

        // Bereinigt Dictionary-Einträge für Spieler, die nicht mehr aktiv sind
        private void CleanupPlayerDictionaries()
        {
            var activePlayers = Targets().ToList();

            // Entferne Einträge für Spieler, die nicht mehr in der Liste sind
            stare.Keys.ToList().Where(p => !activePlayers.Contains(p)).ToList()
                .ForEach(p => stare.Remove(p));
            flee.Keys.ToList().Where(p => !activePlayers.Contains(p)).ToList()
                .ForEach(p => flee.Remove(p));
            lastPos.Keys.ToList().Where(p => !activePlayers.Contains(p)).ToList()
                .ForEach(p => lastPos.Remove(p));
        }

        // ---------- Bewegungs-Helfer ----------

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        private bool PathComplete(Vector3 position)
        {
            var agent = masked.agent;
            if (agent == null || !agent.enabled || !agent.isOnNavMesh) return false;
            if (path == null) path = new NavMeshPath();
            return agent.CalculatePath(position, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        private bool Go(Vector3 position)
        {
            var agent = masked.agent;
            if (agent == null || !agent.enabled || !agent.isOnNavMesh) return false;

            Vector3 nav = RoundManager.Instance.GetNavMeshPosition(position, default(NavMeshHit), 3f, agent.areaMask);
            if (!PathComplete(nav)) return false;

            masked.destination = nav;
            masked.moveTowardsDestination = true;
            masked.movingTowardsTargetPlayer = false;
            if ((nav - lastGo).sqrMagnitude > 1f || !agent.hasPath)
            {
                agent.SetDestination(nav);
                lastGo = nav;
            }
            return true;
        }

        private void Stop()
        {
            var agent = masked.agent;
            if (agent != null && agent.enabled && agent.isOnNavMesh && agent.hasPath)
                agent.ResetPath();
            masked.destination = masked.transform.position;
            lastGo = Vector3.positiveInfinity;
        }

        private void SetRunning(bool value)
        {
            if (running == value) return;
            running = value;
            masked.SetRunningServerRpc(value);
        }
    }
}