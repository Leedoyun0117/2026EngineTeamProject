using LDY.Ending.Core;
using TMPro;
using UnityEngine;

namespace LDY.Ending {
    // 엔딩 스위치와 연출 값. Resources/LDY/Ending/EndingSettings 에 하나만 둔다(LDY/Ending/Create Ending Assets).
    // enabled를 끄거나 이 에셋이 없으면 엔딩 없이 지금까지처럼 선택 화면으로 돌아간다.
    [CreateAssetMenu(menuName = "LDY/Ending/Ending Settings", fileName = "EndingSettings")]
    public sealed class EndingSettings : ScriptableObject {
        public const string ResourcePath = "LDY/Ending/EndingSettings";

        [Tooltip("끄면 마지막 스테이지 클리어 뒤 엔딩 없이 선택 화면으로 돌아간다(기존 동작). Preview 메뉴는 이 값과 무관하게 재생한다")]
        public bool enabled = true;

        public EndingScript script;

        [Header("구간 길이(초, 실제 시간)")]
        [Min(0f)] public float blackoutSeconds = 1f;
        [Min(0f)] public float restoreSeconds = 6.5f;
        [Min(0f)] public float windowCloseSeconds = 0.4f;
        [Min(0f)] public float revealSeconds = 1.6f;
        [Min(0f)] public float line1Seconds = 4.5f;
        [Min(0f)] public float line2Seconds = 4f;
        [Min(0f)] public float pointerSeconds = 6f;
        [Min(0f)] public float fadeOutSeconds = 1.5f;

        [Header("글")]
        [Tooltip("타이핑 속도(초당 글자 수). 0이면 한 번에 다 보인다")] [Min(0f)] public float charsPerSecond = 12f;
        [Tooltip("첫 줄·둘째 줄이 구간 끝에서 사라지는 시간(초)")] [Min(0f)] public float lineFadeSeconds = 0.4f;
        [Tooltip("비우면 UiSkin 글꼴(Galmuri9)")] public TMP_FontAsset lineFont;
        [Tooltip("글꼴 픽셀 격자의 정수배여야 선명하다(Galmuri11 = 12의 배수)")] [Min(1)] public int lineFontSize = 24;
        public Color lineColor = Color.white;

        [Header("건너뛰기")]
        [Tooltip("Space/Enter/클릭을 이만큼 누르고 있으면 건너뛴다(초)")] [Min(0f)] public float skipHoldSeconds = 0.5f;

        [Header("아이콘")]
        [Tooltip("모이는 파일 아이콘 최대 개수(클리어한 스테이지 수만큼, 이 수까지)")] [Min(0)] public int maxIcons = 15;
        [Tooltip("첫 아이콘과 마지막 아이콘의 출발 간격(막대 진행 비율 0~0.95)")] [Range(0f, 0.95f)] public float iconStagger = 0.6f;

        [Header("그림 (비우면 실행 중 찾는다)")]
        [Tooltip("모이는 파일 아이콘. 비우면 씬의 목표(StageGoal) 그림 → UiSkin exe 아이콘")] public Sprite fileIcon;
        [Tooltip("캐릭터. 비우면 지금 플레이어의 그림")] public Sprite characterSprite;
        [Tooltip("위가 비었고 씬에 플레이어도 없을 때(선택 화면에서 Preview 등) 쓰는 캐릭터 그림")] public Sprite fallbackCharacter;
        [Min(1f)] public float characterSize = 96f;
        [Min(1f)] public float iconSize = 24f;
        [Min(1f)] public float pointerSize = 32f;

        [Header("화면")]
        [Tooltip("오버레이 정렬. 클리어 창(950) 위, 로딩 창(1000) 아래라 복귀할 때 로딩 창이 검은 화면 위에 보인다")]
        public int sortingOrder = 960;

        public static EndingSettings Load() => Resources.Load<EndingSettings>(ResourcePath);

        // 앞의 기다림(delay)은 SceneFlow가 넘겨주는 클리어 뒤 대기 시간이다.
        public EndingTimeline BuildTimeline(float delaySeconds) => new EndingTimeline(
            delaySeconds, blackoutSeconds, restoreSeconds, windowCloseSeconds, revealSeconds,
            line1Seconds, line2Seconds, pointerSeconds, fadeOutSeconds);
    }
}
