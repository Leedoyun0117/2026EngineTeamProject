using UnityEngine;

namespace LDY.KeyGuide {
    // 그림·기호·모션 값. 내용(KeyGuideData)과 분리해서 그림만 교체 가능
    // 화살표 스프라이트 비면 글자 기호(◀ ▶)로 대체. ▶ 하나만 넣으면 ◀은 반전 사용
    // Resources/LDY/KeyGuide/KeyGuideSkin.asset (없으면 기본값)
    [CreateAssetMenu(menuName = "LDY/Title/KeyGuideSkin", fileName = "KeyGuideSkin")]
    public sealed class KeyGuideSkin : ScriptableObject {
        public const string ResourcePath = "LDY/KeyGuide/KeyGuideSkin";

        [Header("화살표 그림 (▶ 방향)")] public Sprite arrowNormal;
        public Sprite arrowPressed;
        public Sprite arrowDisabled;

        [Header("그림이 없을 때 쓰는 기호")] public string previousGlyph = "◀";
        public string nextGlyph = "▶";
        public string dotOn = "●";
        public string dotOff = "○";

        [Header("움직임 (모두 unscaled 초)")] [Min(0f)] public float pressSeconds = 0.1f;

        [Min(0f)] public float blinkPeriod = 1f;
        [Range(0f, 1f)] public float blinkMinAlpha = 0.6f;
    }
}
