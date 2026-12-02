using System;
using LDY.Hud.Core;
using UnityEngine;

namespace LDY.Hud {
    [Serializable]
    public sealed class AbilityOutlineColor {
        public AbilityId id;
        public Color color = Color.white;
    }

    // 능력 획득 연출과 "쓸 수 있는 곳" 표시의 조정값. Resources/LDY/AbilityCueSettings 하나만 둔다(F2 "능력 표시" 탭에서 저장).
    [CreateAssetMenu(menuName = "LDY/HUD/Ability Cue Settings", fileName = "AbilityCueSettings")]
    public sealed class AbilityCueSettings : ScriptableObject {
        public const string ResourcePath = "LDY/AbilityCueSettings";

        private static AbilityCueSettings _shared;

        [Header("외곽선")]
        public AbilityOutlineColor[] outlineColors = Array.Empty<AbilityOutlineColor>();
        public Color fallbackColor = Color.white;
        [Tooltip("외곽선 복제 스프라이트용 단색 머티리얼(LDY/SpriteSilhouette)")]
        public Material outlineMaterial;
        [Min(0.05f)] public float blinkPeriod = 0.8f;
        [Range(0f, 1f)] public float blinkMinBrightness = 0.55f;
        [Range(0f, 1f)] public float outOfRangeAlpha = 0.5f;

        [Header("말풍선(캔버스 픽셀)")]
        [Min(0)] public int bubbleHeight = 3;
        [Min(0)] public int bobAmplitude = 2;
        [Min(0.05f)] public float bobPeriod = 1.4f;

        [Header("검색")]
        [Min(0.02f)] public float scanInterval = 0.1f;

        [Header("태영 쉐이더 하이라이트")]
        [Tooltip("켜면 TargetSelector_HTY가 고른 대상에 씌우는 외곽선 머티리얼 대신 원래 머티리얼을 쓰게 한다(태영 코드는 그대로)")]
        public bool hideHtyHighlight;

        [Header("획득 연출")]
        [Min(0f)] public float hitStopSeconds = 0.08f;
        [Min(0f)] public float flySeconds = 0.25f;
        [Min(0)] public int flashFrames = 2;
        [Min(0)] public int bounceFrames = 4;
        [Min(0f)] public float bannerSeconds = 1.5f;
        public string bannerFormat = "{0} 획득!";
        public string hintFormat = "[{0}] 사용";

        [Header("효과음(비워 두면 소리 없음)")]
        public AudioClip absorbClip;
        public AudioClip landClip;
        public AudioClip bannerClip;
        public AudioClip duplicateClip;

        public AcquireTimings Timings =>
            new AcquireTimings(hitStopSeconds, flySeconds, flashFrames, bounceFrames, bannerSeconds);

        public Color ColorOf(AbilityId id) {
            foreach (var entry in outlineColors)
                if (entry != null && entry.id == id)
                    return entry.color;
            return fallbackColor;
        }

        public void SetColor(AbilityId id, Color color) {
            foreach (var entry in outlineColors) {
                if (entry == null || entry.id != id)
                    continue;
                entry.color = color;
                return;
            }

            var list = new System.Collections.Generic.List<AbilityOutlineColor>(outlineColors) {
                new AbilityOutlineColor { id = id, color = color }
            };
            outlineColors = list.ToArray();
        }

        public static AbilityCueSettings Shared {
            get {
                if (_shared != null)
                    return _shared;

                _shared = Resources.Load<AbilityCueSettings>(ResourcePath);
                if (_shared == null) {
                    HudWarnings.Once("cue-settings", $"Resources/{ResourcePath} 없음. 기본값으로 동작(LDY/HUD/5. Build Ability Cue Settings)");
                    _shared = CreateInstance<AbilityCueSettings>();
                }

                return _shared;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetShared() => _shared = null;
    }
}
