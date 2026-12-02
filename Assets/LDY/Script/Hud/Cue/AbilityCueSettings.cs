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

        [Header("외곽선 굵기·진하기")]
        [Tooltip("스프라이트 픽셀 단위 굵기. 2면 PPU 100 스프라이트도 1080p에서 2화면픽셀 안팎")]
        [Range(1, OutlineStyleRules.MaxWidth)] public int outlineWidth = 2;
        [Tooltip("R로 선택된 대상에 더해지는 굵기(px)")]
        [Range(0, 2)] public int selectedExtraWidth = 1;
        [Tooltip("0이면 능력 색 그대로, 올릴수록 채도와 밝기를 키워 또렷하게")]
        [Range(0f, 1f)] public float outlineStrength = 0.5f;

        [Header("말풍선(캔버스 픽셀)")]
        [Min(0)] public int bubbleHeight = 3;
        [Min(0)] public int bobAmplitude = 2;
        [Min(0.05f)] public float bobPeriod = 1.4f;

        [Header("검색")]
        [Min(0.02f)] public float scanInterval = 0.1f;

        [Header("태영 쉐이더 하이라이트")]
        [Tooltip("켜면 TargetSelector_HTY가 고른 대상에 씌우는 외곽선 머티리얼 대신 원래 머티리얼을 쓰게 한다(태영 코드는 그대로)")]
        public bool hideHtyHighlight = true;

        [Header("획득 연출")]
        [Min(0f)] public float hitStopSeconds = 0.08f;
        [Min(0f)] public float flySeconds = 0.25f;
        [Min(0)] public int flashFrames = 2;
        [Min(0)] public int bounceFrames = 4;
        [Min(0f)] public float bannerSeconds = 1.5f;
        public string bannerFormat = "{0} 획득!";
        public string hintFormat = "[{0}] 사용";

        [Header("멈춤 표시")]
        public bool stopCueEnabled = true;
        [Tooltip("번쩍임 밝기·링·파편 개수에 곱해진다. 0이면 연출 없이 틴트와 테두리 장식만")]
        [Range(0f, 1f)] public float stopCueIntensity = 1f;
        [Tooltip("멈춤 틴트용 머티리얼(LDY/SpriteStopTint). 비어 있으면 실행 중에 같은 셰이더로 만든다")]
        public Material stopTintMaterial;
        [Tooltip("RGB는 회색 틴트 색, A는 덧칠 세기(0.6 이하로 잘린다). 대상 그림 위에 약하게 얹힌다")]
        public Color stopTintColor = new Color(0.55f, 0.57f, 0.62f, StopTintRules.DefaultAlpha);
        public Color stopRingColor = new Color(0.78f, 0.8f, 0.84f, 1f);
        [Tooltip("멈춘 대상 스프라이트 경계에서 테두리 장식까지의 거리(px). 능력 외곽선 굵기보다 커야 겹치지 않는다")]
        [Range(2, 8)] public int stopRingMargin = 4;
        [Tooltip("테두리 장식이 한 칸 도는 간격(초)")]
        [Min(0.02f)] public float marqueeStepSeconds = 0.08f;
        [Range(2, 12)] public int marqueeSpacing = 6;
        [Range(1, 6)] public int marqueeDash = 3;
        [Tooltip("멈출 때 흰색 번쩍임(초). 0.06 이하로 잘린다")]
        [Range(0f, StopCueMotion.MaxFlashSeconds)] public float stopFlashSeconds = 0.05f;
        [Tooltip("멈출 때 TimeFreeze 히트스톱(초). 0.04 이하로 잘린다. 0이면 사용 안 함")]
        [Range(0f, StopCueMotion.MaxHitStopSeconds)] public float stopHitStopSeconds = 0.03f;
        [Min(0.05f)] public float stopRingBurstSeconds = 0.25f;
        [Range(2, 24)] public int stopRingBurstRadius = 10;
        [Range(0, 24)] public int releaseDebrisCount = 12;
        [Min(0.05f)] public float releaseDebrisSeconds = 0.4f;
        [Tooltip("파편이 날아가는 속도(칸/초)")]
        [Min(1f)] public float releaseDebrisSpeed = 40f;
        [Header("효과음(비워 두면 소리 없음)")]
        public AudioClip absorbClip;
        public AudioClip landClip;
        public AudioClip bannerClip;
        public AudioClip duplicateClip;
        public AudioClip stopClip;
        public AudioClip releaseClip;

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
