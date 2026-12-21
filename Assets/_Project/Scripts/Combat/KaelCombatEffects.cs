using ShadowArena.CameraSystem;
using UnityEngine;
using ShadowArena.Audio;
using ShadowArena.PSGameplay;
using UnityEngine.Rendering;

namespace ShadowArena.Combat
{
    [DefaultExecutionOrder(30)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SwordHitbox))]
    public sealed class KaelCombatEffects : MonoBehaviour
    {
        [SerializeField] private Material glow;
        [SerializeField] private KaelOrbitCamera orbitCamera;

        private static readonly Color Silver = new(.69f, .87f, 1f, .92f);
        private static readonly Color Ice = new(.40f, .76f, 1f, .92f);
        private static readonly Color Blue = new(.34f, .93f, 1f, .96f);
        private static readonly Color Heavy = new(.62f, .89f, 1f, 1f);
        private static readonly Color Shadow = new(.61f, .27f, 1f, .96f);
        private static readonly Color Parry = new(.53f, 1f, .88f, .98f);
        private static readonly Color Block = new(1f, .67f, .28f, .94f);

        private readonly System.Random noise = new(7216);
        private SwordHitbox sword;
        private PsArsenal arsenal;
        private WeaponParticleEffects.Ticket bladeChargeParticles;
        private WeaponParticleEffects WeaponParticles => arsenal == null ? null : arsenal.WeaponParticles;
        private BladeRibbon ribbon;
        private CombatAfterimages ghosts;
        private Material particleMaterial;
        private ParticleSystem sparks;
        private ParticleSystem flashes;
        private Pulse slash;
        private Pulse charge;
        private Pulse shockwave;
        private Pulse parry;
        private Pulse stepOut;
        private Pulse stepIn;
        private Pulse heavyImpact;
        private Pulse heavyImpactCore;
        private Pulse guardImpact;
        private LineRenderer bladeAura;
        private LineRenderer bladeCore;
        private bool swingFeedbackPlayed;
        private float bladeFrom;
        private float bladeUntil;
        private float swingStarted;
        private float heavyChargeUntil;
        private bool swordAuraActive;
        private bool swordEcho;
        private float swordEchoAt;
        private Color swordEchoTint;
        private float dodgeStart;
        private int dodgeEchoes;
        private bool stepArrived;

        private static readonly Color FrostfireCore = new(.95f, .99f, 1f);
        private FrostfireCombatVfx frostfire;
        private bool frostfireWasEquipped;

        internal static string FrostfireAttackName(int index) => index switch
        {
            0 => "Divine Cleave",
            1 => "Divine Flame",
            2 => "Celestial Sweep",
            _ => "Divine Frostfire Judgment"
        };

        internal void FrostfireSwing(AttackDefinition attack, int index, Transform bladeStart, Transform bladeEnd)
        {
            if (!isActiveAndEnabled) return;
            swingFeedbackPlayed = false;
            frostfire ??= new FrostfireCombatVfx(transform, glow);
            frostfire.Begin(attack, index, bladeStart, bladeEnd, Time.time);
            if (index < 0)
                SceneAudio.At(this, AudioCue.FrostCast, bladeStart.position, .47f, .72f);
        }

        internal void EndFrostfireSwing(bool completed)
        {
            if (completed) frostfire?.End();
            else ClearFrostfireEffects();
        }

        internal void ClearFrostfireEffects()
        {
            frostfire?.Clear();
            WeaponParticles?.ClearFrostfire();
        }

        private void PlayFrostfireRelease()
        {
            bool heavy = frostfire.Heavy;
            SceneAudio.At(this, heavy ? AudioCue.SwordHeavySwing : AudioCue.SwordLightSwing,
                frostfire.BladeCenter, heavy ? 1f : .88f, heavy ? .87f : 1.03f - .05f * frostfire.Index);
        }

        internal void FrostfireHit(DamageResult result)
        {
            if (!isActiveAndEnabled || frostfire == null || !frostfire.Swinging) return;
            Vector3 point = result.Request.Point;
            if (result.Outcome is DamageOutcome.Blocked or DamageOutcome.Parried)
            {
                SwordHit(result, false);
                return;
            }
            if (result.Outcome is not (DamageOutcome.Hit or DamageOutcome.Killed) || result.Damage <= 0) return;

            if (frostfire.Release(Time.time)) PlayFrostfireRelease();
            bool heavy = frostfire.Heavy;
            frostfire.Hit(point, result.Outcome == DamageOutcome.Killed, Time.time);
            if (!swingFeedbackPlayed)
            {
                SceneAudio.At(this, heavy ? AudioCue.SwordHeavyHit : AudioCue.SwordLightHit, point,
                    heavy ? 1f : .90f, heavy ? .86f : 1.08f - .06f * frostfire.Index);
                if (heavy) orbitCamera?.AddImpact(.080f, .19f);
                swingFeedbackPlayed = true;
            }
        }

        private void RenderFrostfire(float now)
        {
            if (arsenal == null) return;
            bool equipped = arsenal.FrostfireEquipped;
            bool justEquipped = equipped && !frostfireWasEquipped;
            frostfireWasEquipped = equipped;
            if (!arsenal.FrostfirePresentation || !arsenal.TryGetFrostfireBlade(out var bladeStart, out var bladeEnd))
            {
                frostfire?.Clear();
                return;
            }

            frostfire ??= new FrostfireCombatVfx(transform, glow);
            if (justEquipped) frostfire.Awaken(now);
            if (frostfire.Render(bladeStart, bladeEnd, now)) PlayFrostfireRelease();
        }

        private static readonly Color ShardSilver = new(.94f, .86f, 1f, .91f);
        private static readonly Color ShardViolet = new(.73f, .39f, 1f, .82f);
        private static readonly Color ShardGold = new(1f, .69f, .25f, .76f);
        private LineRenderer guardianCrest, guardianCoreLine, guardianGround, guardianMeridian;
        private MeshRenderer guardianShell;
        private Mesh guardianMesh;
        private MaterialPropertyBlock guardianTint;
        private float guardianChargeUntil, guardianChargeFrom, guardianIdleAt;
        private WeaponParticleEffects.Ticket guardianCharge;
        private static readonly Color EmeraldLight = new(.36f, 1f, .67f);
        private static readonly Color EmeraldGold = new(1f, .73f, .29f);

        internal void BeginGuardianCharge(Transform core, float until)
        {
            if (core == null) return;
            EndGuardianCharge(true);
            guardianChargeUntil = until;
            guardianChargeFrom = Time.time;
            guardianCharge = WeaponParticles?.Charge(WeaponParticleEffects.Cue.EmeraldSigil, core,
                new Color(.37f, 1f, .62f, .78f), .48f, until) ?? default;
        }

        internal void EndGuardianCharge(bool clear)
        {
            guardianChargeUntil = 0f;
            if (clear) WeaponParticleEffects.Stop(ref guardianCharge);
            else WeaponParticleEffects.Fade(ref guardianCharge, .14f);
        }

        internal void GuardianBarrierStarted()
        {
            WeaponParticles?.Burst(WeaponParticleEffects.Cue.EmeraldSigil, transform.position + Vector3.up * .86f,
                transform.rotation, new Color(.35f, 1f, .66f, .44f), 1.3f, .75f);
            SceneAudio.At(this, AudioCue.ShadowBurst, transform.position, .32f, .76f);
        }

        internal void GuardianImpact(Vector3 point, bool hit, bool parried)
        {
            if (hit)
                SceneAudio.At(this, AudioCue.LightningHit, point, .57f, 1.10f);
            Color tint = parried ? new Color(.90f, .95f, 1f, .78f) :
                hit ? new Color(.92f, .70f, .24f, .92f) : new Color(.44f, .91f, .63f, .70f);
            WeaponParticles?.Burst(WeaponParticleEffects.Cue.EmeraldGold, point, Quaternion.identity,
                tint, hit ? .83f : .46f, hit ? .38f : .24f);
        }

        internal void HideGuardianShieldAura()
        {
            if (guardianCrest == null) return;
            guardianCrest.enabled = guardianCoreLine.enabled = false;
        }

        internal void ClearGuardianEffects()
        {
            EndGuardianCharge(true);
            HideGuardianShieldAura();
            if (guardianShell == null) return;
            guardianShell.enabled = guardianGround.enabled = guardianMeridian.enabled = false;
        }

        private void RenderGuardian(float now)
        {
            var core = arsenal != null ? arsenal.VisibleGuardianCore : null;
            if (core == null) HideGuardianShieldAura();
            else
            {
                if (guardianCrest == null)
                {
                    guardianCrest = CreateBladeLine("Emerald shield sigil", 25);
                    guardianCoreLine = CreateBladeLine("Emerald shield core", 2);
                }
                float charge = guardianChargeUntil > now
                    ? Mathf.SmoothStep(0, 1, (now - guardianChargeFrom) / (guardianChargeUntil - guardianChargeFrom)) : 0;
                guardianCrest.enabled = guardianCoreLine.enabled = true;
                Color gold = EmeraldGold;
                gold.a = .48f + .43f * charge;
                guardianCrest.startColor = guardianCrest.endColor = gold;
                guardianCrest.widthMultiplier = .011f + .015f * charge;
                guardianCoreLine.startColor = Color.white;
                guardianCoreLine.endColor = EmeraldLight;
                guardianCoreLine.widthMultiplier = .032f + .040f * charge;
                Vector3 center = core.position + core.forward * (.009f + .092f * charge);
                guardianCoreLine.SetPosition(0, core.position);
                guardianCoreLine.SetPosition(1, center + core.forward * .024f);
                for (int i = 0; i < guardianCrest.positionCount; i++)
                {
                    float angle = i * Mathf.PI / 12f + now * .83f;
                    float radius = (.108f + .19f * charge) * (i % 4 == 2 ? 1.14f : 1f);
                    guardianCrest.SetPosition(i, center + (core.right * Mathf.Cos(angle) + core.up * Mathf.Sin(angle)) * radius);
                }
                if (now >= guardianIdleAt)
                {
                    guardianIdleAt = now + 1.10f;
                    WeaponParticles?.Burst(WeaponParticleEffects.Cue.EmeraldGold, core.position,
                        core.rotation, new Color(.39f, 1f, .68f, .58f), .28f, .24f);
                }
            }

            float until = arsenal != null ? arsenal.GuardianActiveUntil : 0f;
            float opacity = arsenal != null && arsenal.GuardianPresentation && until > 0f
                ? Mathf.Clamp01((until + .24f - now) / .38f) : 0f;
            if (opacity <= 0)
            {
                if (guardianShell != null) guardianShell.enabled = guardianGround.enabled = guardianMeridian.enabled = false;
                return;
            }

            if (guardianShell == null) BuildGuardianShell();
            guardianShell.enabled = guardianGround.enabled = guardianMeridian.enabled = true;
            guardianTint.SetColor("_Tint", new Color(.14f, .86f, .48f, .24f * opacity));
            guardianShell.SetPropertyBlock(guardianTint);
            Color ring = EmeraldGold;
            ring.a = .70f * opacity;
            guardianGround.startColor = guardianGround.endColor = ring;
            ring = EmeraldLight;
            ring.a = .51f * opacity;
            guardianMeridian.startColor = guardianMeridian.endColor = ring;

            for (int i = 0; i < guardianGround.positionCount; i++)
            {
                float angle = i * Mathf.PI / 18f + now * .64f;
                float radius = i % 6 == 3 ? .93f : .86f;
                guardianGround.SetPosition(i, transform.position +
                    new Vector3(Mathf.Cos(angle) * radius, .045f, Mathf.Sin(angle) * radius));
            }
            for (int i = 0; i <= 12; i++)
            {
                float angle = i * Mathf.PI / 6f + now * .40f;
                guardianMeridian.SetPosition(i, transform.position +
                    new Vector3(Mathf.Cos(angle) * .866f, .87f + (i % 2 == 0 ? .19f : -.19f), Mathf.Sin(angle) * .866f));
            }
        }

        private void BuildGuardianShell()
        {
            var shell = new GameObject("Guardian Barrier shell");
            shell.transform.SetParent(transform, false);
            shell.transform.localPosition = Vector3.up * .99f;
            var filter = shell.AddComponent<MeshFilter>();
            guardianShell = shell.AddComponent<MeshRenderer>();
            guardianShell.sharedMaterial = glow;
            guardianShell.shadowCastingMode = ShadowCastingMode.Off;
            guardianShell.receiveShadows = false;
            guardianTint = new MaterialPropertyBlock();
            const int rings = 10, sides = 24;
            var positions = new Vector3[(rings + 1) * (sides + 1)];
            var colors = new Color[positions.Length];
            var triangles = new int[rings * sides * 6];
            for (int row = 0; row <= rings; row++)
            {
                float elevation = Mathf.Lerp(-Mathf.PI * .5f, Mathf.PI * .5f, row / (float)rings);
                for (int side = 0; side <= sides; side++)
                {
                    float azimuth = side * Mathf.PI * 2f / sides;
                    int index = row * (sides + 1) + side;
                    positions[index] = new Vector3(Mathf.Cos(azimuth) * Mathf.Cos(elevation) * .91f,
                        Mathf.Sin(elevation) * .99f, Mathf.Sin(azimuth) * Mathf.Cos(elevation) * .91f);
                    colors[index] = new Color(1, 1, 1, row % 3 == 0 ? .46f : .19f);
                    if (row == rings || side == sides) continue;
                    int next = index + sides + 1;
                    int k = (row * sides + side) * 6;
                    triangles[k] = index;
                    triangles[k + 1] = next;
                    triangles[k + 2] = index + 1;
                    triangles[k + 3] = index + 1;
                    triangles[k + 4] = next;
                    triangles[k + 5] = next + 1;
                }
            }
            guardianMesh = new Mesh { name = "Guardian Barrier surface", vertices = positions, colors = colors, triangles = triangles };
            filter.sharedMesh = guardianMesh;
            guardianGround = CreateBladeLine("Guardian ground sigil", 37);
            guardianGround.widthMultiplier = .031f;
            guardianMeridian = CreateBladeLine("Guardian hexagon band", 13);
            guardianMeridian.widthMultiplier = .022f;
        }

        private LineRenderer shardAura;
        private LineRenderer shardCore;
        private LineRenderer shardSeal;
        private WeaponParticleEffects.Ticket shardCharge;
        private float shardChargeFrom;
        private float shardChargeUntil;
        private float shardNextSpark;

        internal void BeginShardpiercerCharge(Transform tip, float release)
        {
            EndShardpiercerCharge(true);
            shardChargeFrom = Time.time;
            shardChargeUntil = release;
            shardCharge = WeaponParticles?.Charge(WeaponParticleEffects.Cue.ShardpiercerCharge,
                tip, ShardViolet, .79f, release) ?? default;
        }

        internal void EndShardpiercerCharge(bool interrupted)
        {
            if (interrupted) WeaponParticleEffects.Stop(ref shardCharge);
            else WeaponParticleEffects.Fade(ref shardCharge, .11f);
            shardChargeUntil = 0f;
            if (shardSeal != null) shardSeal.enabled = false;
        }

        internal void ShardpiercerContact(Vector3 point, bool parried = false)
        {
            WeaponParticles?.Burst(WeaponParticleEffects.Cue.ShardpiercerHit, point, Quaternion.identity,
                parried ? new Color(.66f, .96f, 1f, .83f) : ShardGold, .46f, .23f);
        }

        internal void ShardpiercerImpact(Vector3 point)
        {
            WeaponParticles?.Burst(WeaponParticleEffects.Cue.ShardpiercerHit, point, Quaternion.identity,
                ShardSilver, .90f, .32f);
            WeaponParticles?.Burst(WeaponParticleEffects.Cue.ShardpiercerGold, point, Quaternion.identity,
                ShardGold, .81f, .23f);
            orbitCamera?.AddImpact(.044f, .13f);
        }

        internal void HideShardpiercerAura()
        {
            if (shardAura == null) return;
            shardAura.enabled = shardCore.enabled = shardSeal.enabled = false;
        }

        private void RenderShardpiercer(float now)
        {
            if (arsenal == null || !arsenal.TryGetShardpiercerTip(out var tip))
            {
                HideShardpiercerAura();
                return;
            }
            if (shardAura == null)
            {
                shardAura = CreateBladeLine("Shardpiercer lightning filaments", 13);
                shardCore = CreateBladeLine("Shardpiercer silver point", 2);
                shardSeal = CreateBladeLine("Shardpiercer charge seal", 37);
            }

            bool charging = now < shardChargeUntil;
            float strength = charging ? Mathf.SmoothStep(.22f, 1f,
                Mathf.InverseLerp(shardChargeFrom, shardChargeUntil, now)) : .22f;
            Vector3 axis = (tip.position - tip.parent.position).normalized;
            Vector3 side = Vector3.Cross(axis, transform.up).normalized;
            if (side.sqrMagnitude < .02f) side = transform.right;
            Vector3 up = Vector3.Cross(axis, side);
            shardAura.enabled = shardCore.enabled = true;
            shardAura.widthMultiplier = .014f + .018f * strength;
            shardAura.startColor = new Color(.67f, .31f, 1f, .30f);
            shardAura.endColor = ShardViolet;
            shardCore.widthMultiplier = .014f + .036f * strength;
            shardCore.startColor = ShardViolet;
            shardCore.endColor = ShardSilver;
            shardCore.SetPosition(0, tip.position - axis * (.08f + .09f * strength));
            shardCore.SetPosition(1, tip.position + axis * (.035f + .05f * strength));
            for (int i = 0; i < shardAura.positionCount; i++)
            {
                float t = i / (shardAura.positionCount - 1f);
                float a = now * (charging ? 19f : 9f) + t * 15f;
                Vector3 drift = side * Mathf.Sin(a) + up * Mathf.Cos(a);
                shardAura.SetPosition(i, Vector3.Lerp(tip.parent.position, tip.position, .25f + .75f * t) +
                    drift * (Mathf.Sin(t * Mathf.PI) * (.015f + .065f * strength)));
            }
            shardSeal.enabled = charging;
            if (charging)
            {
                shardSeal.widthMultiplier = .015f + .012f * strength;
                shardSeal.startColor = shardSeal.endColor = ShardGold;
                Vector3 center = tip.position - axis * .09f;
                for (int i = 0; i < shardSeal.positionCount; i++)
                {
                    float angle = 2f * Mathf.PI * i / (shardSeal.positionCount - 1) + now * 4f;
                    float radius = (.10f + .19f * strength) * (i % 6 == 3 ? 1.20f : 1f);
                    shardSeal.SetPosition(i, center + radius * (side * Mathf.Cos(angle) + up * Mathf.Sin(angle)));
                }
            }
            else if (now >= shardNextSpark)
            {
                shardNextSpark = now + 1.12f;
                WeaponParticles?.Burst(WeaponParticleEffects.Cue.ShardpiercerGold, tip.position,
                    Quaternion.identity, new Color(1f, .71f, .32f, .44f), .18f, .18f);
            }
        }

        private void Awake()
        {
            sword = GetComponent<SwordHitbox>();
            if (PsArsenal.Supports(gameObject.scene.path)) arsenal = GetComponent<PsArsenal>();
            if (glow == null)
            {
                Debug.LogError("Kael combat effects require a glow material.", this);
                enabled = false;
                return;
            }
            ribbon = new BladeRibbon(transform, glow);
            ghosts = new CombatAfterimages(transform, glow);
            particleMaterial = new Material(glow) { name = "Combat sparks soft edge" };
            particleMaterial.SetFloat("_SoftEdge", 1f);
            sparks = CreateParticles("Contact sparks", ParticleSystemRenderMode.Stretch, 220, .44f);
            flashes = CreateParticles("Contact flashes", ParticleSystemRenderMode.Billboard, 48, 0f);
            slash = new Pulse(transform, glow, "Shadow Slash wave", 33);
            charge = new Pulse(transform, glow, "Shadow Burst charge", 33);
            shockwave = new Pulse(transform, glow, "Shadow Burst shockwave", 49);
            parry = new Pulse(transform, glow, "Perfect Parry pulse", 33);
            stepOut = new Pulse(transform, glow, "Shadow Step origin", 29);
            stepIn = new Pulse(transform, glow, "Shadow Step arrival", 29);
            heavyImpact = new Pulse(transform, glow, "Heavy contact shockwave", 33);
            heavyImpactCore = new Pulse(transform, glow, "Heavy contact pressure arc", 21);
            guardImpact = new Pulse(transform, glow, "Block contact arc", 17);
            bladeAura = CreateBladeLine("Ancient Sword aura", 15);
            bladeCore = CreateBladeLine("Ancient Sword silver core", 2);
        }

        private LineRenderer CreateBladeLine(string name, int points)
        {
            var aura = new GameObject(name);
            aura.transform.SetParent(transform, false);
            var line = aura.AddComponent<LineRenderer>();
            line.sharedMaterial = glow;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.positionCount = points;
            line.enabled = false;
            return line;
        }

        internal static Color SwordTint(int index, bool frostfire) => frostfire ? FrostfireCore :
            index switch { 0 => Silver, 1 => new Color(1f, .82f, .45f), 2 => Blue, _ => Heavy };

        internal void RifleKick() => orbitCamera?.AddImpact(.022f, .11f);

        internal void RangedImpact(DamageResult result, Color tint)
        {
            if (!isActiveAndEnabled || result.Damage <= 0 ||
                result.Outcome is not (DamageOutcome.Hit or DamageOutcome.Killed)) return;
            Flash(result.Request.Point, result.Outcome == DamageOutcome.Killed ? .46f : .30f, tint, .085f);
        }

        internal void Swing(AttackDefinition attack, int index)
        {
            if (!isActiveAndEnabled) return;
            SceneAudio.At(this, index < 0 ? AudioCue.SwordHeavySwing : AudioCue.SwordLightSwing,
                transform.position + Vector3.up, .94f, index >= 0 ? .97f + .025f * index : 1f);
            swingFeedbackPlayed = false;
            bool enhanced = PsArsenal.Supports(gameObject.scene.path);
            Color color = enhanced ? SwordTint(index, false) :
                index switch { 0 => Silver, 1 => Ice, 2 => Blue, _ => Heavy };
            float innerEdge = index switch { 0 => .32f, 1 => .24f, 2 => .14f, _ => 0f };
            float lifetime = index switch { 0 => .15f, 1 => .17f, 2 => .19f, _ => .24f };
            float spine = index switch { 0 => .84f, 1 => .76f, 2 => .67f, _ => .61f };
            if (arsenal != null)
            {
                lifetime *= 1.17f;
                spine *= .90f;
            }
            float rim = index < 0 ? .70f : .35f;
            if (enhanced)
            {
                lifetime *= index >= 2 || index < 0 ? 1.12f : 1f;
                rim = index switch { 1 => .56f, 2 => .62f, -1 => .83f, _ => rim };
            }
            ribbon.Begin(color, innerEdge, lifetime, spine, rim, interpolate: true);
            bladeFrom = Time.time + Mathf.Max(.045f, attack.HitStart - (index < 0 ? .19f : .12f));
            bladeUntil = Time.time + Mathf.Min(attack.Duration, attack.HitEnd + .07f);
            swingStarted = Time.time;
            heavyChargeUntil = index < 0 ? bladeFrom : 0f;
            swordAuraActive = true;
            swordEcho = index != 0;
            swordEchoAt = attack.HitStart + Time.time;
            swordEchoTint = new Color(color.r, color.g, color.b, index == 1 ? .16f : .24f);
            WeaponParticleEffects.Stop(ref bladeChargeParticles);
            if (index < 0)
                bladeChargeParticles = WeaponParticles?.Trail(WeaponParticleEffects.Cue.ElectricCharge, sword.BladeBase,
                    Quaternion.identity, Silver, .60f, heavyChargeUntil - Time.time) ?? default;
        }

        internal void EndSwing()
        {
            WeaponParticleEffects.Stop(ref bladeChargeParticles);
            if (swordAuraActive)
            {
                ribbon.Clear();
                ghosts.ClearSword();
            }
            bladeUntil = 0f;
            heavyChargeUntil = 0f;
            swordAuraActive = false;
            swordEcho = false;
            if (bladeAura != null) bladeAura.enabled = false;
            if (bladeCore != null) bladeCore.enabled = false;
        }

        internal void SwordHit(DamageResult result, bool heavy)
        {
            if (!isActiveAndEnabled || result.Outcome == DamageOutcome.Ignored) return;
            Vector3 point = result.Request.Point;
            if (result.Outcome is DamageOutcome.Blocked or DamageOutcome.Parried)
            {
                Color defense = result.Outcome == DamageOutcome.Blocked ? Block : Parry;
                Scatter(point, -transform.forward + Vector3.up, defense, 12, 3.2f, .21f);
                Flash(point, .40f, defense, .08f);
                WeaponParticles?.Burst(result.Outcome == DamageOutcome.Blocked ? WeaponParticleEffects.Cue.SilverSparks :
                    WeaponParticleEffects.Cue.ElectricHit, point, Quaternion.identity, defense, .60f, .30f);
                return;
            }
            if (result.Damage <= 0) return;
            bool strongFeedback = !PsArsenal.Supports(gameObject.scene.path) || !swingFeedbackPlayed;
            if (strongFeedback)
                SceneAudio.At(this, heavy ? AudioCue.SwordHeavyHit : AudioCue.SwordLightHit, point);
            swingFeedbackPlayed = true;
            Color tint = heavy ? Blue : Silver;
            Scatter(point, result.Request.Impulse.normalized + Vector3.up * .5f,
                tint, heavy ? 28 : 12, heavy ? 6.2f : 3.8f, heavy ? .35f : .23f);
            Flash(point, heavy ? .79f : .37f, heavy ? Heavy : Silver, heavy ? .14f : .085f);
            if (heavy)
            {
                Vector3 direction = Vector3.ProjectOnPlane(result.Request.Impulse, Vector3.up).normalized;
                if (direction == Vector3.zero) direction = transform.forward;
                WeaponParticles?.Burst(WeaponParticleEffects.Cue.SilverSparks, point, Quaternion.LookRotation(direction),
                    Heavy, result.Outcome == DamageOutcome.Killed ? 1.06f : .84f, .36f);
                heavyImpact.Play(point, direction, .18f, arsenal != null ? 1.76f : 1.48f, 114f, .10f, .29f, Blue);
                heavyImpactCore.Play(point + Vector3.up * .055f, direction, .12f, .94f, 96f, .043f, .20f, Heavy);
                if (strongFeedback && orbitCamera != null) orbitCamera.AddImpact(.075f, .19f);
            }
            if (result.Outcome == DamageOutcome.Killed)
                Scatter(point, Vector3.up, Silver, 7, 1.8f, .37f);
        }

        internal void SwordSurface(RaycastHit contact)
        {
            if (!isActiveAndEnabled) return;
            Scatter(contact.point, contact.normal, Block, 8, 3.2f, .20f);
            Flash(contact.point, .24f, Block, .055f);
            WeaponParticles?.Burst(WeaponParticleEffects.Cue.Dust, contact.point + contact.normal * .03f,
                Quaternion.FromToRotation(Vector3.up, contact.normal), new Color(.82f, .68f, .49f, .70f), .50f, .36f);
        }

        internal void Defense(DamageResult result)
        {
            if (!isActiveAndEnabled) return;
            Vector3 point = result.Request.Point;
            var cue = result.Outcome switch
            {
                DamageOutcome.Blocked => AudioCue.Block,
                DamageOutcome.Parried => AudioCue.Parry,
                DamageOutcome.Hit when result.Damage > 0 => AudioCue.KaelHurt,
                DamageOutcome.Killed => AudioCue.KaelDeath,
                _ => AudioCue.None
            };
            SceneAudio.At(this, cue, point);
            if (result.Outcome == DamageOutcome.Blocked)
            {
                Scatter(point, transform.forward + Vector3.up, Block, 13, 3.8f, .23f);
                Flash(point, .41f, Block, .09f);
                guardImpact.Play(point, transform.forward, .13f, .48f, 64f, .07f, .15f, Block);
                WeaponParticles?.Burst(WeaponParticleEffects.Cue.SilverSparks, point, Quaternion.identity, Block, .63f, .31f);
            }
            else if (result.Outcome == DamageOutcome.Parried)
            {
                Scatter(point, transform.forward + Vector3.up * .35f, Parry, 29, 6f, .30f);
                Flash(point, .92f, Parry, .16f);
                parry.Play(point, transform.forward, .20f, 1.58f, 180f, .085f, .25f, Parry);
                WeaponParticles?.Burst(WeaponParticleEffects.Cue.ElectricHit, point, Quaternion.identity, Parry, .78f, .32f);
                if (orbitCamera != null) orbitCamera.AddImpact(.040f, .13f);
            }
        }

        internal void Dodge()
        {
            if (arsenal != null && arsenal.ShardpiercerEquipped) arsenal.ClearShardpiercerPresentation();
            if (frostfireWasEquipped) ClearFrostfireEffects();
            if (!isActiveAndEnabled) return;
            dodgeStart = Time.time;
            dodgeEchoes = 2;
            ghosts.Capture(Time.time);
        }

        internal void SkillStarted(ShadowSkill skill, float windup)
        {
            if (!isActiveAndEnabled) return;
            switch (skill)
            {
                case ShadowSkill.Slash:
                    ribbon.Begin(Shadow, .02f, .21f);
                    bladeFrom = Time.time;
                    bladeUntil = Time.time + windup + .20f;
                    Flash(sword.BladeTip, .38f, Shadow, .14f);
                    break;
                case ShadowSkill.Step:
                    SceneAudio.At(this, AudioCue.ShadowStep, transform.position + Vector3.up * .55f);
                    ghosts.Capture(Time.time);
                    stepOut.Play(GroundPulseCenter(), transform.forward, .16f, 1.08f, 180f, .085f, .22f, Shadow);
                    Scatter(GroundPulseCenter(), Vector3.up, Shadow, 14, 2.5f, .22f);
                    break;
                case ShadowSkill.Burst:
                    charge.Play(GroundPulseCenter(), transform.forward, 2.1f, .36f, 180f, .11f, windup, Shadow);
                    Scatter(transform.position + Vector3.up * .7f, Vector3.up, Shadow, 23, 2.7f, windup);
                    break;
            }
        }

        internal void FinishStep() => stepArrived = true;

        internal void SkillReleased(bool burst, float range)
        {
            if (!isActiveAndEnabled) return;
            Vector3 origin = burst ? GroundPulseCenter() : transform.position + Vector3.up * .75f;
            SceneAudio.At(this, burst ? AudioCue.ShadowBurst : AudioCue.ShadowSlash, origin);
            if (burst)
            {
                charge.Stop();
                shockwave.Play(origin, transform.forward, .5f, range, 180f, .16f, .43f, Shadow);
                parry.Play(origin + Vector3.up * .16f, transform.forward, .24f, range * .8f, 180f, .09f, .30f, Ice);
                Scatter(origin + Vector3.up * .23f, Vector3.up * .45f, Shadow, 64, 9f, .48f);
                Flash(origin + Vector3.up * .7f, 2.5f, Shadow, .21f);
            }
            else
            {
                slash.Play(origin, transform.forward, .65f, range, 42f, .16f, .34f, Shadow);
                Scatter(sword.BladeTip, transform.forward, Shadow, 21, 6.9f, .29f);
            }
        }

        internal void SkillHit(DamageResult result)
        {
            if (!isActiveAndEnabled || result.Damage <= 0) return;
            Scatter(result.Request.Point, Vector3.up + result.Request.Impulse.normalized, Shadow, 16, 4.2f, .27f);
            Flash(result.Request.Point, .66f, Shadow, .14f);
        }

        internal void InterruptSkill()
        {
            if (!isActiveAndEnabled) return;
            charge.Stop();
            EndSwing();
        }

        private void LateUpdate()
        {
            float now = Time.time;
            RenderBladeAura(now);
            RenderFrostfire(now);
            RenderShardpiercer(now);
            if (glow != null) RenderGuardian(now);
            if (now >= bladeFrom && now <= bladeUntil) ribbon.Write(sword.BladeBase, sword.BladeTip, now);
            if (swordEcho && now >= swordEchoAt)
            {
                swordEcho = false;
                if (now <= bladeUntil)
                {
                    ghosts.CaptureSword(now, swordEchoTint);
                    if (heavyChargeUntil > 0f)
                        WeaponParticles?.Burst(WeaponParticleEffects.Cue.HeavyArc,
                            Vector3.Lerp(sword.BladeBase, sword.BladeTip, .38f), transform.rotation, Heavy, .60f, .25f);
                }
            }
            ribbon.Render(now);
            if (dodgeEchoes > 0 && now >= dodgeStart + (3 - dodgeEchoes) * .062f)
            {
                ghosts.Capture(now);
                dodgeEchoes--;
            }
            if (stepArrived)
            {
                stepArrived = false;
                ghosts.Capture(now);
                stepIn.Play(GroundPulseCenter(), transform.forward, .20f, .94f, 180f, .11f, .24f, Ice);
                Scatter(GroundPulseCenter(), Vector3.up, Shadow, 19, 3.4f, .24f);
            }
            ghosts.Render(now);
            slash.Render(now);
            charge.Render(now);
            shockwave.Render(now);
            parry.Render(now);
            stepOut.Render(now);
            stepIn.Render(now);
            heavyImpact.Render(now);
            heavyImpactCore.Render(now);
            guardImpact.Render(now);
        }

        private void RenderBladeAura(float now)
        {
            bladeAura.enabled = swordAuraActive && now <= bladeUntil &&
                (now >= bladeFrom || now < heavyChargeUntil);
            bladeCore.enabled = bladeAura.enabled;
            if (!bladeAura.enabled) return;
            Vector3 root = sword.BladeBase;
            Vector3 tip = sword.BladeTip;
            Vector3 tangent = (tip - root).normalized;
            Vector3 side = Vector3.Cross(tangent, transform.forward).normalized;
            if (side.sqrMagnitude < .01f) side = transform.right;
            Vector3 up = Vector3.Cross(tangent, side);
            float chargeProgress = heavyChargeUntil > now ? Mathf.InverseLerp(swingStarted, heavyChargeUntil, now) : 1f;
            chargeProgress = Mathf.SmoothStep(0f, 1f, chargeProgress);
            if (now < heavyChargeUntil)
                WeaponParticleEffects.Move(bladeChargeParticles, Vector3.Lerp(root, tip, chargeProgress),
                    Quaternion.identity, Mathf.Lerp(.42f, 1f, chargeProgress));
            float fade = Mathf.Clamp01((bladeUntil - now) / .09f);
            bladeAura.startWidth = Mathf.Lerp(.012f, arsenal != null ? .092f : .076f, chargeProgress) * fade;
            bladeAura.endWidth = bladeAura.startWidth * .40f;
            bladeAura.startColor = new Color(Blue.r, Blue.g, Blue.b, .48f * fade);
            bladeAura.endColor = new Color(Heavy.r, Heavy.g, Heavy.b, .83f * fade);
            bladeCore.startWidth = bladeAura.startWidth * .38f;
            bladeCore.endWidth = bladeCore.startWidth * .46f;
            bladeCore.startColor = new Color(Heavy.r, Heavy.g, Heavy.b, .37f * fade);
            bladeCore.endColor = new Color(.94f, .98f, 1f, .77f * fade);
            bladeCore.SetPosition(0, root);
            bladeCore.SetPosition(1, Vector3.Lerp(root, tip, chargeProgress));
            for (int i = 0; i < bladeAura.positionCount; i++)
            {
                float t = (float)i / (bladeAura.positionCount - 1);
                float angle = t * 10.5f - (now - swingStarted) * 15f;
                Vector3 coil = side * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                bladeAura.SetPosition(i, Vector3.Lerp(root, tip, t * chargeProgress) +
                    coil * (Mathf.Sin(t * Mathf.PI) * .055f * fade));
            }
        }

        private Vector3 GroundPulseCenter() => transform.position + Vector3.up * .15f;

        private void Flash(Vector3 point, float size, Color color, float seconds)
        {
            flashes.Emit(new ParticleSystem.EmitParams
            {
                position = point,
                velocity = Vector3.zero,
                startColor = color,
                startSize = size,
                startLifetime = seconds
            }, 1);
        }

        private void Scatter(Vector3 point, Vector3 direction, Color color, int count, float speed, float seconds)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 random = new(NextSigned(), NextSigned(), NextSigned());
                Vector3 drift = (direction * .60f + random).normalized;
                sparks.Emit(new ParticleSystem.EmitParams
                {
                    position = point,
                    velocity = drift * (speed * (.32f + Unit() * .68f)),
                    startSize = .024f + Unit() * .075f,
                    startColor = color,
                    startLifetime = seconds * (.58f + Unit() * .42f)
                }, 1);
            }
        }

        private float Unit() => (float)noise.NextDouble();
        private float NextSigned() => Unit() * 2f - 1f;

        private ParticleSystem CreateParticles(string name, ParticleSystemRenderMode mode, int capacity, float gravity)
        {
            var child = new GameObject(name);
            child.transform.SetParent(transform, false);
            var system = child.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            var main = system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = capacity;
            main.gravityModifier = gravity;
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(.75f, .38f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = particleMaterial;
            renderer.renderMode = mode;
            renderer.lengthScale = 2f;
            renderer.velocityScale = .18f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            system.Play(false);
            return system;
        }

        private void OnDisable()
        {
            ClearFrostfireEffects();
            arsenal?.ClearShardpiercerPresentation();
            EndShardpiercerCharge(true);
            HideShardpiercerAura();
            ClearGuardianEffects();
            EndSwing();
            dodgeEchoes = 0;
            stepArrived = false;
            ribbon?.Clear();
            ghosts?.Clear();
            slash?.Stop();
            charge?.Stop();
            shockwave?.Stop();
            parry?.Stop();
            stepOut?.Stop();
            stepIn?.Stop();
            heavyImpact?.Stop();
            heavyImpactCore?.Stop();
            guardImpact?.Stop();
            if (sparks != null) sparks.Clear();
            if (flashes != null) flashes.Clear();
        }

        private void OnDestroy()
        {
            if (guardianMesh != null) Destroy(guardianMesh);
            ribbon?.Dispose();
            frostfire?.Dispose();
            ghosts?.Dispose();
            if (particleMaterial != null) Destroy(particleMaterial);
        }

        private sealed class Pulse
        {
            private readonly LineRenderer line;
            private readonly Vector3[] points;
            private Vector3 origin;
            private Vector3 forward;
            private Color color;
            private float born;
            private float seconds;
            private float startRadius;
            private float endRadius;
            private float halfAngle;

            internal Pulse(Transform parent, Material material, string name, int segments)
            {
                var child = new GameObject(name);
                child.transform.SetParent(parent, false);
                line = child.AddComponent<LineRenderer>();
                line.sharedMaterial = material;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.positionCount = segments;
                line.numCapVertices = 2;
                line.enabled = false;
                points = new Vector3[segments];
            }

            internal void Play(Vector3 center, Vector3 direction, float start, float end, float arc,
                float width, float duration, Color tint)
            {
                origin = center;
                forward = direction;
                startRadius = start;
                endRadius = end;
                halfAngle = arc;
                seconds = duration;
                color = tint;
                born = Time.time;
                line.startWidth = width;
                line.endWidth = width;
                line.enabled = true;
                Render(born);
            }

            internal void Render(float now)
            {
                if (!line.enabled) return;
                float progress = (now - born) / seconds;
                if (progress >= 1f)
                {
                    Stop();
                    return;
                }
                float ease = 1f - (1f - progress) * (1f - progress);
                float radius = Mathf.Lerp(startRadius, endRadius, ease);
                line.startColor = line.endColor = new Color(color.r, color.g, color.b, color.a * (1f - progress));
                for (int i = 0; i < points.Length; i++)
                {
                    float angle = Mathf.Lerp(-halfAngle, halfAngle, (float)i / (points.Length - 1));
                    points[i] = origin + Quaternion.AngleAxis(angle, Vector3.up) * forward * radius;
                }
                line.SetPositions(points);
            }

            internal void Stop() => line.enabled = false;
        }
    }
}
