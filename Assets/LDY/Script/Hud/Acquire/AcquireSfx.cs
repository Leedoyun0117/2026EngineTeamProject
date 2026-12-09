using LDY.Audio;
using LDY.Audio.Core;
using UnityEngine;

namespace LDY.Hud {
    public enum AcquireSound {
        Absorb,
        Land,
        Banner,
        Duplicate
    }

    // 클립은 AbilityCueSettings에서 연결, 비어 있으면 무시
    [RequireComponent(typeof(AudioSource))]
    public sealed class AcquireSfx : MonoBehaviour {
        private AudioSource _source;

        public void Play(AcquireSound sound) {
            // 흡수 순간(히트스톱 시작)만 흡수·교체 소리. 나머지 단계는 AbilityCueSettings 클립이 있을 때만
            if (sound == AcquireSound.Absorb)
                SfxPlayer.Play(SfxKey.AbilityAbsorb);

            var clip = Clip(AbilityCueSettings.Shared, sound);
            if (clip == null)
                return;

            _source ??= GetComponent<AudioSource>();
            _source.PlayOneShot(clip);
        }

        private static AudioClip Clip(AbilityCueSettings settings, AcquireSound sound) {
            switch (sound) {
                case AcquireSound.Absorb: return settings.absorbClip;
                case AcquireSound.Land: return settings.landClip;
                case AcquireSound.Banner: return settings.bannerClip;
                default: return settings.duplicateClip;
            }
        }
    }
}
