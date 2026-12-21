using System;
using System.Collections.Generic;
using System.Text;
using ShadowArena.Character;
using ShadowArena.Combat;
using ShadowArena.Enemy;
using ShadowArena.Input;
using ShadowArena.Settings;
using UnityEngine;
using UnityEngine.AI;

namespace ShadowArena.Diagnostics
{
    internal static class RuntimeDiagnostics
    {
        private static readonly List<Contact> Pending = new();
        private static Damageable player;
        private static int session;
        private static int nextAttack;
        private static int motorFrame;
        private static Vector2 kaelInput;
        private static Vector2 motorInput;
        private static Vector3 requestedTravel;
        private static Vector3 actualTravel;
        private static CollisionFlags collisions;
        private static string lastMovementKey;
        private static float nextInputLog;

        internal static bool Supports(Component component) => component != null &&
            (component.gameObject.scene.path == FoundationScenes.FallenVillage ||
             component.gameObject.scene.path == FoundationScenes.WhisperingForest);

        internal static bool IsEnabled(Damageable owner) => player != null && player == owner && Supports(owner);

        internal static string LatestAttack { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            player = null;
            session++;
            nextAttack = 0;
            Pending.Clear();
            ResetReadouts();
        }

        private static void ResetReadouts()
        {
            motorFrame = -1;
            kaelInput = motorInput = Vector2.zero;
            requestedTravel = actualTravel = Vector3.zero;
            collisions = CollisionFlags.None;
            lastMovementKey = null;
            nextInputLog = 0f;
            LatestAttack = "No attacks recorded.";
        }

        internal static void SetEnabled(Damageable owner, bool enabled)
        {
            if (enabled ? !Supports(owner) || IsEnabled(owner) : !IsEnabled(owner)) return;
            player = enabled ? owner : null;
            session++;
            Pending.Clear();
            ResetReadouts();
            Debug.Log($"[Runtime Debug] {owner.gameObject.scene.name} · {(enabled ? "enabled" : "disabled")}", owner);
        }

        internal static void RecordMotor(KaelMotor motor, Vector2 input, Vector2 used,
            Vector3 requested, Vector3 actual, CollisionFlags flags)
        {
            if (player == null || player.gameObject != motor.gameObject || !Supports(player)) return;
            motorFrame = Time.frameCount;
            kaelInput = input;
            motorInput = used;
            requestedTravel = requested;
            actualTravel = actual;
            collisions = flags;
        }

        internal static string ReadMovement(WebcamCombatControl webcam)
        {
            Vector2 hand = webcam.HandMove;
            bool motorCurrent = motorFrame >= Time.frameCount - 1 && motorFrame >= 0;
            string reason = webcam.MovementDiagnosticReason;
            string state = $"{webcam.DiagnosticCameraState} / {webcam.Mode} / {reason}";
            string key = $"{state}/{webcam.DiagnosticDetectedHands}/{webcam.DiagnosticLeftGate}/" +
                         $"{webcam.LeftHand.HasTracking}/{webcam.RightHand.HasTracking}/" +
                         $"{webcam.LeftHand.Profile != null}/{webcam.RightHand.Profile != null}/" +
                         $"{Application.isFocused}/{webcam.SettingsOpen}/{motorCurrent}/{motorInput != Vector2.zero}";
            string vectors = $"HandMove {Vector(hand)} · KaelInput {(motorCurrent ? Vector(kaelInput) : "not sampled")}" +
                             $" · KaelMotor {(motorCurrent ? Vector(motorInput) : "not sampled")}";
            if (key != lastMovementKey && Time.unscaledTime >= nextInputLog)
            {
                lastMovementKey = key;
                nextInputLog = Time.unscaledTime + .25f;
                Debug.Log($"[Runtime Debug · Input] {webcam.gameObject.scene.name} · {state} · {vectors}", webcam);
            }

            // Do not catch or replace a gameplay exception. Report a request that never returned.
            for (int index = Pending.Count - 1; index >= 0; index--)
            {
                var contact = Pending[index];
                if (contact.Frame >= Time.frameCount) continue;
                Pending.RemoveAt(index);
                contact.Refresh();
                contact.Attack.Finish("Damage request did not return");
                // Finish can remove other unfinished contacts from this same attack.
                index = Mathf.Min(index, Pending.Count);
            }

            return $"{state}\nFocus {Application.isFocused} · Controls {(webcam.SettingsOpen ? "open" : "closed")}\n" +
                $"Vision observations (last frame): {webcam.DiagnosticDetectedHands} · Left movement gate: {webcam.DiagnosticLeftGate}\n" +
                $"{Hand("Left", webcam.LeftHand)}\n{Hand("Right", webcam.RightHand)}\n" +
                $"{vectors}\nGesture {webcam.GestureStatus}\n" +
                (motorCurrent
                    ? $"Motor frame {motorFrame} · planar world delta requested {Planar(requestedTravel)} · actual {Planar(actualTravel)} m · {collisions}"
                    : "No current motor sample");
        }

        private static string Hand(string name, HandGestureRecognizer hand) =>
            $"{name} · {(hand.HasTracking ? "tracked" : "untracked")} · {hand.Confidence:P0} · " +
            $"profile {(hand.Profile != null ? "ready" : "missing")} · {hand.DiagnosticPose}";

        private static string Vector(Vector2 value) => FormattableString.Invariant($"({value.x:+0.00;-0.00;0.00}, {value.y:+0.00;-0.00;0.00})");

        private static string Planar(Vector3 value) => FormattableString.Invariant($"({value.x:F3}, {value.z:F3})");

        internal static AttackTrace Begin(Damageable owner, string kind, string detail) =>
            IsEnabled(owner) ? new AttackTrace(++nextAttack, owner, kind, detail) : null;

        internal static void HealthChanged(HealthSystem health, bool listeners)
        {
            var contact = Find(health);
            if (contact == null) return;
            contact.Changed = listeners ? "dispatched" : "no subscribers";
            contact.After = health.Current;
        }

        internal static void EnemyChanged(HealthSystem health)
        {
            var contact = Find(health);
            if (contact != null) contact.EnemyReceivedChanged = true;
        }

        internal static void EnemyResolved(HealthSystem health, DamageResult result)
        {
            var contact = Find(health);
            if (contact == null) return;
            contact.EnemyReceivedResolved = true;
            contact.Result = result.Outcome.ToString();
        }

        private static Contact Find(HealthSystem health)
        {
            if (player == null) return null;
            for (int index = Pending.Count - 1; index >= 0; index--)
                if (Pending[index].Target.Health == health) return Pending[index];
            return null;
        }

        private static bool IsEnemy(Damageable target) => target != null && Supports(target) && target.TryGetComponent<EnemyController>(out _) &&
            (target.name == "Goblin_Scout" || target.name == "Goblin_Scout(Clone)" ||
             target.name == "Skeleton_Warrior" || target.name == "Skeleton_Warrior(Clone)" ||
             target.name == "Shadow_Wolf" || target.name == "Shadow_Wolf(Clone)");

        internal sealed class AttackTrace
        {
            private readonly int epoch = session;
            private readonly int id;
            private readonly int startedFrame = Time.frameCount;
            private readonly float startedAt = Time.unscaledTime;
            private readonly string scene;
            private readonly Damageable attacker;
            private readonly string kind;
            private readonly string detail;
            private readonly Dictionary<EntityId, string> rejected = new();
            private readonly List<Contact> contacts = new();
            private int queries;
            private int rawOverlaps;
            private int excludedReceives;
            private bool sawHurtbox;
            private bool finished;
            private float lastQueryAt = -1f;

            private bool Active => !finished && epoch == session && IsEnabled(attacker);

            internal AttackTrace(int id, Damageable attacker, string kind, string detail)
            {
                this.id = id;
                this.attacker = attacker;
                this.kind = kind;
                this.detail = detail;
                scene = attacker.gameObject.scene.name;
            }

            internal void ShapeQuery(int count)
            {
                if (!Active) return;
                queries++;
                rawOverlaps += count;
                lastQueryAt = Time.unscaledTime;
            }

            internal void RejectInvalid(Collider collider, Damageable target, bool alreadySampled)
            {
                if (!Active || alreadySampled) return;
                string reason = target == null ? "Hurtbox has no target" :
                    target == attacker ? "self target" :
                    target.Faction == CombatFaction.Neutral || attacker.Faction == CombatFaction.Neutral ? "neutral faction" :
                    target.Faction == attacker.Faction ? "same faction" :
                    target.Health == null ? "no HealthSystem" :
                    !target.Health.IsAlive ? "target already dead" : "target validation rejected";
                Reject(collider, true, target, "Ignored", reason, -1f);
            }

            internal void Reject(Collider collider, bool hurtbox, Damageable target, string outcome, string reason, float distance)
            {
                if (!Active) return;
                sawHurtbox |= hurtbox;
                if (target == null && collider != null) target = collider.GetComponentInParent<Damageable>();
                if (!IsEnemy(target)) return;
                EntityId targetId = target.gameObject.GetEntityId();
                if (rejected.ContainsKey(targetId)) return;
                if (distance < 0f) distance = Vector3.Distance(attacker.transform.position, target.transform.position);
                foreach (var contact in contacts)
                    if (contact.Target == target) return;
                string hp = target.Health != null ? target.Health.Current.ToString() : "—";
                rejected.Add(targetId, $"{target.name} #{targetId} · {outcome} ({reason}) · Hurtbox {hurtbox} · {distance:F2} m · " +
                    $"{attacker.Faction} → {target.Faction} · HP {hp} (unchanged)");
            }

            internal Contact BeginContact(Damageable target, float distance)
            {
                if (!Active) return null;
                sawHurtbox = true;
                if (!IsEnemy(target))
                {
                    excludedReceives++;
                    return null;
                }
                rejected.Remove(target.gameObject.GetEntityId());
                var contact = new Contact(this, attacker, target, distance);
                contacts.Add(contact);
                Pending.Add(contact);
                return contact;
            }

            internal void Finish(string reason)
            {
                if (!Active) return;
                finished = true;
                string outcome = contacts.Count > 0 ? "Resolved target(s)" :
                    rejected.Count > 0 ? "Rejected target(s)" : excludedReceives > 0 ? "Contacts outside diagnostic scope" :
                    queries == 0 ? "No active hitbox" : "Missed (no eligible contact)";
                if (contacts.Count == 1 && rejected.Count == 0) outcome = contacts[0].Result;
                LatestAttack = $"#{id} {kind} {detail} · {outcome}";
                var message = new StringBuilder(
                    $"[Runtime Debug · Combat] {scene} · #{id} t={startedAt:F3}s frame={startedFrame} · {kind} {detail} · {outcome}" +
                    $"\nHitbox active: {queries > 0} · queries={queries} · raw overlaps={rawOverlaps} · Hurtbox found={sawHurtbox}" +
                    $" · last query={lastQueryAt:F3}s · contacts outside scope={excludedReceives} · {reason}");
                foreach (var pair in rejected) message.Append("\n").Append(pair.Value);
                foreach (var contact in contacts)
                {
                    if (Pending.Remove(contact)) contact.Refresh();
                    message.Append("\n").Append(contact.Describe());
                }
                Debug.Log(message.ToString(), attacker);
            }
        }

        internal sealed class Contact
        {
            internal readonly AttackTrace Attack;
            internal readonly Damageable Target;
            internal readonly int Frame = Time.frameCount;
            private readonly float sampledAt = Time.unscaledTime;
            private readonly EntityId id;
            private readonly string name;
            private readonly CombatFaction attackerFaction;
            private readonly CombatFaction targetFaction;
            private readonly float distance;
            private readonly int before;
            private readonly EnemyState? stateBefore;
            private int? damage;
            private EnemyState? stateAfter;
            private int activeColliders;
            private int totalColliders;
            private string agentState = "absent";
            internal int After;
            internal string Changed = "not fired";
            internal string Result = "Incomplete";
            internal bool EnemyReceivedChanged;
            internal bool EnemyReceivedResolved;

            internal Contact(AttackTrace attack, Damageable attacker, Damageable target, float distance)
            {
                Attack = attack;
                Target = target;
                id = target.gameObject.GetEntityId();
                name = target.name;
                attackerFaction = attacker.Faction;
                targetFaction = target.Faction;
                this.distance = distance;
                before = After = target.Health.Current;
                stateBefore = target.GetComponent<EnemyController>()?.State;
            }

            internal void Complete(DamageResult result)
            {
                Pending.Remove(this);
                Result = result.Outcome.ToString();
                damage = result.Damage;
                Refresh();
            }

            internal void Refresh()
            {
                if (Target == null) return;
                After = Target.Health.Current;
                stateAfter = Target.GetComponent<EnemyController>()?.State;
                var agent = Target.GetComponent<NavMeshAgent>();
                if (agent != null) agentState = agent.enabled ? "enabled" : "disabled";
                if (After != 0 && stateAfter != EnemyState.Dead) return;
                var colliders = Target.GetComponentsInChildren<Collider>(true);
                totalColliders = colliders.Length;
                activeColliders = 0;
                foreach (Collider collider in colliders)
                    if (collider.enabled && collider.gameObject.activeInHierarchy) activeColliders++;
            }

            internal string Describe()
            {
                string death = After == 0 || stateAfter == EnemyState.Dead
                    ? $" · colliders active={activeColliders}/{totalColliders} · NavMeshAgent={agentState}" : "";
                return $"{name} #{id} · t={sampledAt:F3}s · {Result} · Hurtbox true · {distance:F2} m · " +
                    $"{attackerFaction} → {targetFaction} · HP {before}→{After} · actual damage={damage?.ToString() ?? "no result"}" +
                    $" · Changed={Changed} · EnemyHealth Changed={EnemyReceivedChanged}/Resolved={EnemyReceivedResolved}" +
                    $" · AI {stateBefore}→{stateAfter} · entered Dead={stateBefore != EnemyState.Dead && stateAfter == EnemyState.Dead}{death}";
            }
        }
    }
}
