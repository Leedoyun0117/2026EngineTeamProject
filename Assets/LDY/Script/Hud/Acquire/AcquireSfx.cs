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

    // 획득 연출 효과음 호출 지점. 클립은 AbilityCueSettings에서 연결하고, 비어 있으면 아무것도 하지 않는다.
    [RequireComponent(typeof(AudioSource))]
    public sealed class AcquireSfx : MonoBehaviour {
        private AudioSource _source;

        public void Play(AcquireSound sound) {
            // 흡수 순간(히트스톱 시작)에만 능력 흡수·교체 소리. 나머지 단계는 AbilityCueSettings 클립이 있을 때만 난다.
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
