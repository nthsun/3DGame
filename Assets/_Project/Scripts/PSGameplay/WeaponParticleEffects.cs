using ShadowArena.Combat;
using ShadowArena.Enemy;
using UnityEngine;

namespace ShadowArena.PSGameplay
{
    // Presentation only. Entries consume positions and outcomes from the existing combat simulation.
    internal sealed class WeaponParticleEffects
    {
        internal enum Cue
        {
            SilverSparks, HeavyArc, MuzzleFlash, Dust, Smoke, PoisonCloud, GreenImpact,
            IceBurst, IceMist, ElectricCharge, ElectricHit, SlimeDrops, SlimeSplash, RifleCharge, IceCharge, IceShards, RifleImpact,
            StinkCharge, StinkTrail, StinkBloom, SlimeCharge, SlimeTrail, SlimeImpact,
            FrostfireMist, FrostfireGold, FrostfireCharge, FrostfireArc, FrostfireFlash, FrostfireShards,
            ShardpiercerCharge, ShardpiercerHit, ShardpiercerGold,
            EmeraldSigil, EmeraldGold
        }

        internal readonly struct Ticket
        {
            internal readonly Slot Entry;
            internal readonly uint Generation;

            internal Ticket(Slot entry)
            {
                Entry = entry;
                Generation = entry.Generation;
            }
        }

        internal sealed class Slot
        {
            internal readonly Transform Pose;
            internal readonly ParticleSystem[] Systems;
            internal readonly float[] Emission;
            internal uint Generation;
            internal bool Active, Burst, Following;
            internal float Start, Until, Scale, ChargeEnd;
            internal Transform Anchor;
            internal Vector3 Offset;
            internal Damageable Target;
            internal EnemyMovement Frost;

            internal Slot(GameObject prefab, Transform parent)
            {
                Pose = Object.Instantiate(prefab, parent, false).transform;
                Pose.gameObject.name = prefab.name;
                Systems = Pose.GetComponentsInChildren<ParticleSystem>(true);
                Emission = new float[Systems.Length];
                for (int i = 0; i < Systems.Length; i++)
                    Emission[i] = Systems[i].emission.rateOverTimeMultiplier;
            }

            internal void Stop()
            {
                foreach (ParticleSystem system in Systems)
                    system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                Pose.gameObject.SetActive(false);
                Active = false;
                Following = false;
                Anchor = null;
                Target = null;
                Frost = null;
            }
        }

        private const int PerCue = 3;
        private const int ActiveBudget = 18;
        private const int SupplementalBudget = 9;
        private const int SupplementalStart = (int)Cue.StinkCharge * PerCue;
        private const int FrostfireStart = (int)Cue.FrostfireMist * PerCue;
        private const int FrostfireBudget = 8;
        private const int ShardpiercerStart = (int)Cue.ShardpiercerCharge * PerCue;
        private const int ShardpiercerBudget = 6;
        private const int EmeraldStart = (int)Cue.EmeraldSigil * PerCue;
        private const int EmeraldBudget = 5;
        private readonly GameObject root;
        private readonly GameObject[] prefabs;
        private readonly Slot[] slots;

        internal WeaponParticleEffects(Transform owner)
        {
            root = new GameObject("Weapon particle pool");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, owner.gameObject.scene);
            var cues = System.Enum.GetValues(typeof(Cue));
            prefabs = new GameObject[cues.Length];
            slots = new Slot[cues.Length * PerCue];
            foreach (Cue cue in cues)
            {
                Cue source = cue switch
                {
                    Cue.FrostfireMist => Cue.IceMist,
                    Cue.FrostfireGold => Cue.SilverSparks,
                    Cue.FrostfireCharge => Cue.IceCharge,
                    Cue.FrostfireArc => Cue.HeavyArc,
                    Cue.FrostfireFlash => Cue.IceBurst,
                    Cue.FrostfireShards => Cue.IceShards,
                    Cue.ShardpiercerCharge => Cue.ElectricCharge,
                    Cue.ShardpiercerHit => Cue.ElectricHit,
                    Cue.ShardpiercerGold => Cue.SilverSparks,
                    Cue.EmeraldGold => Cue.SilverSparks,
                    _ => cue
                };
                var prefab = cue == Cue.EmeraldSigil ? Resources.Load<GameObject>("Legendary/EmeraldGuardianVfx") :
                    source == cue ? Resources.Load<GameObject>("WeaponParticles/" + cue) : prefabs[(int)source];
                prefabs[(int)cue] = prefab;
                if (prefab != null && source == cue) slots[(int)cue * PerCue] = new Slot(prefab, root.transform);
            }
        }

        internal void Burst(Cue cue, Vector3 point, Quaternion rotation, Color tint, float scale, float maximumLifetime)
        {
            Start(cue, point, rotation, tint, scale, maximumLifetime, true);
        }

        internal Ticket Trail(Cue cue, Vector3 point, Quaternion rotation, Color tint, float scale, float safetyLifetime)
        {
            var entry = Start(cue, point, rotation, tint, scale, safetyLifetime, false);
            return entry == null ? default : new Ticket(entry);
        }

        internal Ticket Charge(Cue cue, Transform anchor, Color tint, float scale, float until)
        {
            if (anchor == null || until <= Time.time) return default;
            var entry = Start(cue, anchor.position, anchor.rotation, tint, scale, until - Time.time, false);
            if (entry == null) return default;
            entry.Following = true;
            entry.Anchor = anchor;
            entry.ChargeEnd = until;
            ApplyCharge(entry, Time.time);
            return new Ticket(entry);
        }

        internal void FrostOn(Damageable target, EnemyMovement movement, Color tint, Vector3 contact)
        {
            if (target == null || !target.Health.IsAlive || movement.PsFrostUntil <= Time.time) return;
            foreach (Slot live in slots)
                if (live != null && live.Active && live.Frost == movement) return;

            Vector3 offset = target.transform.InverseTransformPoint(contact);
            bool enhanced = PsArsenal.Supports(target.gameObject.scene.path);
            var entry = Start(enhanced ? Cue.IceMist : Cue.Smoke, contact, Quaternion.identity, tint,
                enhanced ? .58f : .47f, movement.PsFrostUntil - Time.time, false);
            if (entry == null) return;
            entry.Following = true;
            entry.Anchor = target.transform;
            entry.Target = target;
            entry.Offset = offset;
            entry.Frost = movement;
        }

        private Slot Start(Cue cue, Vector3 point, Quaternion rotation, Color tint, float scale, float lifetime, bool burst)
        {
            if (root == null) return null;
            int type = (int)cue;
            if (prefabs[type] == null) return null;
            // The extra Stink/Slime layers cannot exhaust the other weapons' budget.
            bool frostfire = type >= (int)Cue.FrostfireMist;
            bool supplemental = type >= (int)Cue.StinkCharge;
            bool shardpiercer = type >= (int)Cue.ShardpiercerCharge;
            bool emerald = type >= (int)Cue.EmeraldSigil;
            int begin = emerald ? EmeraldStart : shardpiercer ? ShardpiercerStart :
                frostfire ? FrostfireStart : supplemental ? SupplementalStart : 0;
            int end = emerald ? slots.Length : shardpiercer ? EmeraldStart : frostfire ? ShardpiercerStart :
                supplemental ? FrostfireStart : SupplementalStart;
            int active = 0;
            for (int j = begin; j < end; j++)
                if (slots[j] != null && slots[j].Active) active++;
            int budget = emerald ? EmeraldBudget : shardpiercer ? ShardpiercerBudget : frostfire ? FrostfireBudget :
                supplemental ? SupplementalBudget : ActiveBudget;
            if (active >= budget) return null;

            int start = type * PerCue;
            for (int i = start; i < start + PerCue; i++)
            {
                if (slots[i] != null && slots[i].Active) continue;
                Slot entry = slots[i] ??= new Slot(prefabs[type], root.transform);
                entry.Generation++;
                entry.Active = true;
                entry.Burst = burst;
                entry.Start = Time.time;
                entry.Until = Time.time + lifetime;
                entry.ChargeEnd = 0f;
                entry.Scale = scale;
                entry.Pose.SetPositionAndRotation(point, rotation);
                entry.Pose.localScale = Vector3.one * scale;
                foreach (ParticleSystem system in entry.Systems)
                {
                    system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                    var main = system.main;
                    main.startColor = tint;
                }
                for (int j = 0; j < entry.Systems.Length; j++)
                {
                    var emission = entry.Systems[j].emission;
                    emission.rateOverTimeMultiplier = entry.Emission[j];
                }

                entry.Pose.gameObject.SetActive(true);
                foreach (ParticleSystem system in entry.Systems)
                    system.Play(false);
                return entry;
            }

            return null;
        }

        internal static void Move(Ticket ticket, Vector3 point, Quaternion rotation, float scaleMultiplier = 1f)
        {
            if (!IsCurrent(ticket)) return;
            ticket.Entry.Pose.SetPositionAndRotation(point, rotation);
            ticket.Entry.Pose.localScale = Vector3.one * (ticket.Entry.Scale * scaleMultiplier);
        }

        internal static bool IsCurrent(Ticket ticket) => ticket.Entry != null && ticket.Entry.Active &&
            ticket.Entry.Generation == ticket.Generation;

        internal static void Stop(ref Ticket ticket)
        {
            if (IsCurrent(ticket)) ticket.Entry.Stop();
            ticket = default;
        }

        internal static void Fade(ref Ticket ticket, float seconds)
        {
            if (IsCurrent(ticket))
            {
                var entry = ticket.Entry;
                foreach (var system in entry.Systems)
                    system.Stop(false, ParticleSystemStopBehavior.StopEmitting);
                entry.Following = false;
                entry.Anchor = null;
                entry.ChargeEnd = 0f;
                entry.Burst = true;
                entry.Start = Time.time;
                entry.Until = Time.time + seconds;
            }
            ticket = default;
        }

        internal void Tick(float now)
        {
            foreach (Slot entry in slots)
            {
                if (entry == null || !entry.Active) continue;
                if (entry.Frost != null) entry.Until = entry.Frost.PsFrostUntil;

                if (now >= entry.Until ||
                    (entry.Following && (entry.Anchor == null || !entry.Anchor.gameObject.activeInHierarchy)) ||
                    (entry.Frost != null && (entry.Target == null || !entry.Target.Health.IsAlive)) ||
                    (entry.Burst && now > entry.Start + .04f && !IsAlive(entry)))
                {
                    entry.Stop();
                    continue;
                }
                if (entry.Following)
                    entry.Pose.SetPositionAndRotation(entry.Anchor.TransformPoint(entry.Offset), entry.Anchor.rotation);
                if (entry.ChargeEnd > 0f) ApplyCharge(entry, now);
            }
        }

        private static bool IsAlive(Slot entry)
        {
            foreach (ParticleSystem system in entry.Systems)
                if (system.IsAlive(false)) return true;
            return false;
        }

        private static void ApplyCharge(Slot entry, float now)
        {
            float strength = Mathf.SmoothStep(.35f, 1f, Mathf.InverseLerp(entry.Start, entry.ChargeEnd, now));
            entry.Pose.localScale = Vector3.one * (entry.Scale * strength);
            for (int i = 0; i < entry.Systems.Length; i++)
            {
                var emission = entry.Systems[i].emission;
                emission.rateOverTimeMultiplier = entry.Emission[i] * strength;
            }
        }

        internal bool FrostfireReady => prefabs[(int)Cue.FrostfireMist] != null &&
            prefabs[(int)Cue.FrostfireGold] != null && prefabs[(int)Cue.FrostfireCharge] != null &&
            prefabs[(int)Cue.FrostfireArc] != null && prefabs[(int)Cue.FrostfireFlash] != null &&
            prefabs[(int)Cue.FrostfireShards] != null;

        internal void ClearFrostfire()
        {
            if (root == null) return;
            for (int i = FrostfireStart; i < ShardpiercerStart; i++)
                if (slots[i] != null && slots[i].Active) slots[i].Stop();
        }

        internal bool ShardpiercerReady => prefabs[(int)Cue.ShardpiercerCharge] != null &&
            prefabs[(int)Cue.ShardpiercerHit] != null && prefabs[(int)Cue.ShardpiercerGold] != null;

        internal void ClearShardpiercer()
        {
            if (root == null) return;
            for (int i = ShardpiercerStart; i < EmeraldStart; i++)
                if (slots[i] != null && slots[i].Active) slots[i].Stop();
        }

        internal bool EmeraldReady => prefabs[(int)Cue.EmeraldSigil] != null &&
            prefabs[(int)Cue.EmeraldGold] != null;

        internal void ClearEmerald()
        {
            if (root == null) return;
            for (int i = EmeraldStart; i < slots.Length; i++)
                if (slots[i] != null && slots[i].Active) slots[i].Stop();
        }

        internal void Clear()
        {
            if (root == null) return;
            foreach (Slot entry in slots)
                if (entry != null && entry.Active) entry.Stop();
        }

        internal void Dispose()
        {
            Clear();
            if (root != null) Object.Destroy(root);
        }
    }
}
