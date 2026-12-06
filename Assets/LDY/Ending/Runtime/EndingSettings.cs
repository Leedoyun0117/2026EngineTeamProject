using LDY.Ending.Core;
using TMPro;
using UnityEngine;

namespace LDY.Ending {
    // 엔딩(크레딧) 스위치와 연출 값. Resources/LDY/Ending/EndingSettings 에 하나만 둔다(LDY/Ending/Create Ending Assets).
    // enabled를 끄거나 이 에셋이 없으면 크레딧 없이 지금까지처럼 선택 화면으로 돌아간다.
    [CreateAssetMenu(menuName = "LDY/Ending/Ending Settings", fileName = "EndingSettings")]
    public sealed class EndingSettings : ScriptableObject {
        public const string ResourcePath = "LDY/Ending/EndingSettings";

        [Tooltip("끄면 마지막 스테이지 클리어 뒤 크레딧 없이 선택 화면으로 돌아간다(기존 동작). Preview 메뉴는 이 값과 무관하게 재생한다")]
        public bool enabled = true;

        public EndingScript script;

        [Tooltip("팀 크레딧(Assets/LDY/Data/CreditData.asset). 읽기만 한다. 타입(LDY.Script.CreditData)은 다른 어셈블리라 ScriptableObject로 받아 " +
                 "필드(entries[].role, names[])를 그대로 읽는다")]
        public ScriptableObject creditData;

        [Header("길이(초, 실제 시간)")]
        [Min(0f)] public float blackoutSeconds = 1f;
        [Tooltip("스크롤 속도(캔버스 픽셀/초, 640x360 기준). 줄 수에 따라 스크롤 시간이 정해진다. 실제 길이는 시작할 때 로그에 나온다")]
        [Min(0f)] public float scrollPixelsPerSecond = 18f;
        [Tooltip("스크롤이 끝나고 마지막 줄을 보여 주는 시간")] [Min(0f)] public float endHoldSeconds = 2f;
        [Min(0f)] public float fadeOutSeconds = 1.5f;

        [Header("글꼴 (본문은 UiSkin 글꼴 Galmuri9)")]
        [Tooltip("제목·마지막 줄 글꼴. 비우면 UiSkin 글꼴")] public TMP_FontAsset titleFont;
        [Tooltip("글꼴 픽셀 격자의 정수배여야 선명하다(Galmuri11 = 12의 배수)")] [Min(1)] public int titleFontSize = 24;
        [Min(1)] public int thanksFontSize = 12;

        [Header("건너뛰기")]
        [Tooltip("Space/Enter/클릭을 이만큼 누르고 있으면 건너뛴다(초)")] [Min(0f)] public float skipHoldSeconds = 0.5f;

        [Header("화면")]
        [Tooltip("오버레이 정렬. 클리어 창(950) 위, 로딩 창(1000) 아래라 복귀할 때 로딩 창이 검은 화면 위에 보인다")]
        public int sortingOrder = 960;

        public static EndingSettings Load() => Resources.Load<EndingSettings>(ResourcePath);

        // 앞의 기다림(delay)은 SceneFlow가 넘겨주는 클리어 뒤 대기 시간이다.
        public CreditsTimeline BuildTimeline(float delaySeconds, float scrollDistance) => new CreditsTimeline(
            delaySeconds, blackoutSeconds, CreditsLook.ScrollSeconds(scrollDistance, scrollPixelsPerSecond),
            endHoldSeconds, fadeOutSeconds);
    }
}
