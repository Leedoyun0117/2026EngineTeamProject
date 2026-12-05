using UnityEngine;

namespace LDY.KeyGuide {
    // 키 가이드의 그림·기호·움직임 값. 내용(KeyGuideData)과 따로 둬서 그림만 바꿀 수 있게 한다.
    // 화살표 스프라이트가 비어 있으면 글자 기호(◀ ▶)로 대신 그린다. 스프라이트는 ▶ 방향 하나만 넣으면 ◀은 뒤집어 쓴다.
    // Resources/LDY/KeyGuide/KeyGuideSkin.asset (없으면 기본값으로 동작)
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
