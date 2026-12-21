using UnityEngine;
using UnityEngine.Audio;

namespace ShadowArena.Audio
{
    public enum AudioCue
    {
        None, SwordLightSwing, SwordHeavySwing, SwordLightHit, SwordHeavyHit, Rifle, RifleImpact,
        StinkCast, StinkImpact, FrostCast, FrostFreeze, LightningCast, LightningHit, SlimeCast,
        SlimeSplash, MagicCast, ShadowSlash, ShadowStep, ShadowBurst, Block, Parry, KaelHurt, KaelDeath,
        FootLeft, FootRight, Jump, Landing, GoblinAttack, GoblinHurt, GoblinDeath, SkeletonAttack,
        SkeletonHurt, SkeletonDeath, WolfAttack, WolfHurt, WolfDeath, UiClick, UiEquip
    }

    public enum AudioBus { Master, Music, Ambience, SFX, UI }

    public sealed class AudioBank : ScriptableObject
    {
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private AudioClip[] effects;
        [SerializeField] private AudioClip villageMusic, forestMusic, villageAmbience, forestAmbience;
        internal AudioMixer Mixer => mixer;
        internal AudioClip Effect(AudioCue cue) => (int)cue > 0 && (int)cue < effects.Length ? effects[(int)cue] : null;
        internal AudioClip Music(bool forest) => forest ? forestMusic : villageMusic;
        internal AudioClip Ambience(bool forest) => forest ? forestAmbience : villageAmbience;
    }
}
