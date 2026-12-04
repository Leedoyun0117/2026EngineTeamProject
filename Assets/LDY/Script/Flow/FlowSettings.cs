using UnityEngine;

namespace LDY.Flow {
    // 신호선 색 한 쌍(평소·켜짐·신호 점).
    [System.Serializable]
    public struct WireColorSet {
        public Color dim;
        public Color lit;
        public Color pulse;

        public static WireColorSet[] Defaults() => new[] {
            new WireColorSet { dim = new Color(0.65f, 0.88f, 1.00f, 0.85f), lit = new Color(0.25f, 0.85f, 1.00f, 1f), pulse = new Color(1f, 1f, 1f, 1f) },
            new WireColorSet { dim = new Color(1.00f, 0.65f, 0.30f, 0.85f), lit = new Color(1.00f, 0.85f, 0.20f, 1f), pulse = new Color(1f, 1f, 0.85f, 1f) },
            new WireColorSet { dim = new Color(0.55f, 0.95f, 0.60f, 0.85f), lit = new Color(0.35f, 1.00f, 0.45f, 1f), pulse = new Color(0.9f, 1f, 0.9f, 1f) },
            new WireColorSet { dim = new Color(1.00f, 0.60f, 0.85f, 0.85f), lit = new Color(1.00f, 0.40f, 0.80f, 1f), pulse = new Color(1f, 0.92f, 0.98f, 1f) },
        };
    }

    // Resources/LDY/FlowSettings 에 하나만 둔다. 부트스트랩이 이걸 읽어 흐름 서비스를 만든다.
    [CreateAssetMenu(menuName = "LDY/Flow/FlowSettings", fileName = "FlowSettings")]
    public sealed class FlowSettings : ScriptableObject {
        public const string ResourcePath = "LDY/FlowSettings";

        public StageCatalog catalog;
        public UiSkin skin;
        public string titleScenePath = "Assets/Scenes/LDY_TitleScene.unity";
        public string selectScenePath = "Assets/LDY/Scenes/StageSelect.unity";
        [Tooltip("일시정지 설정 창이 BGM/SFX 음량을 거는 믹서. Build Flow Assets가 채운다")]
        public UnityEngine.Audio.AudioMixer audioMixer;

        [Min(0f)] public float loadingMinSeconds = 0.6f;
        [Min(0f)] public float restartDelaySeconds = 0.8f;
        [Min(0f)] public float clearReturnDelaySeconds;

        [Tooltip("스테이지 안에서 Backspace를 이만큼 눌러야 현재 스테이지를 다시 시작한다(초). 로딩 창이 읽히도록 0.5가 기본")]
        [Min(0f)] public float quickRestartHoldSeconds = 0.5f;

        [Tooltip("Backspace를 이 시간 넘게 눌러야 로딩 창이 뜬다(초). 스치기만 했을 때 깜빡이지 않게 하는 지연. 시간은 누른 순간부터 센다")]
        [Min(0f)] public float quickRestartShowDelaySeconds = 0.1f;

        [Header("재시작 연출 (브라운관 TV)")]
        [Tooltip("재시작할 때 화면이 세로로 눌려 줄이 되고 점으로 모이며 꺼지는 시간(초). 0이면 한 번에 꺼진다")]
        [Min(0f)] public float tvOffSeconds = 0.25f;

        [Tooltip("씬이 다시 열린 뒤 점이 줄로 퍼지고 세로로 펼쳐지며 켜지는 시간(초). 0이면 한 번에 켜진다")]
        [Min(0f)] public float tvOnSeconds = 0.25f;

        [Tooltip("완전히 꺼진 채 머무는 시간(초). 꺼짐이 한 박자 읽히게 하는 값")]
        [Min(0f)] public float tvBlackHoldSeconds = 0.05f;

        [Header("UI 움직임")]
        [Tooltip("창이 위에서 아래로 내려와 자리 잡는 시간(초). 0이면 움직임 없이 바로 뜬다")]
        [Min(0f)] public float uiSlideSeconds = 0.15f;

        [Tooltip("창이 내려오기 시작하는 높이 차이(캔버스 픽셀, 640x360 기준). 0이면 움직임 없음")]
        [Min(0f)] public float uiSlidePixels = 24f;

        [Tooltip("로딩 창이 열릴 때 위에서 내려오는 움직임을 쓴다. 꺼 두면(기본) 열리는 즉시 제자리에 나타난다. 다른 창의 움직임과는 무관")]
        public bool loadingSlide;

        [Header("클리어 후 노드 이동 연출")]
        [Tooltip("끄면 예전처럼 클리어 직후 스테이지 선택으로 돌아간다")]
        public bool clearAutoAdvance = true;

        [Tooltip("노드 이동 연출 전체 시간(초). 창이 내려오는 시간(UI 움직임)을 포함한다. 그동안 다음 씬을 미리 연다. 기본 2.5")]
        [Min(0.2f)] public float clearNodeSeconds = 2.5f;

        [Tooltip("연출이 끝난 뒤 화면 전체가 하얗게 번쩍이는 올라감+내려감 시간(초). 가장 밝은 순간에 다음 씬이 활성화되고, 내려감은 새 장면이 그려진 뒤에 시작한다. 활성화에 걸린 시간은 이 값에 포함되지 않는다. 0이면 번쩍임 없이 바로 전환")]
        [Min(0f)] public float clearFlashSeconds = 0.35f;

        [Tooltip("번쩍임의 색(알파는 무시하고 곡선이 정한다). 기본 #FFF4D6 크림색. 에셋에 값이 없으면 이 코드 기본값을 쓴다")]
        public Color clearFlashColor = new Color32(0xFF, 0xF4, 0xD6, 0xFF);

        [Tooltip("다음 스테이지로 넘어온 뒤 TV 켜짐 연출(재시작과 같은 연출)을 보여 준다. 끄면 번쩍임 하강만 나온다. 연출이 끝날 때까지 입력은 잠겨 있다")]
        public bool clearArrivalTv = true;

        [Tooltip("자동 이동으로 도착했을 때(번쩍임·TV 켜짐이 끝난 뒤) 새 노드가 켜지는 노드 창을 보여 준다. 끄면 도착 직후 바로 플레이")]
        public bool clearArrivalNode = true;

        [Tooltip("도착 노드 창이 떠서 올라가기 시작할 때까지의 시간(초). 창이 내려오는 시간을 포함한다. 올라가기 시작할 때 입력 잠금이 풀리고 타이머가 0부터 흐른다")]
        [Min(0f)] public float clearArrivalNodeSeconds = 1.2f;

        [Tooltip("연출이 끝났는데 미리 로드가 아직일 때, 이 시간(초)을 넘겨 기다리면 그때부터 로딩 창을 보인다")]
        [Min(0f)] public float clearPreloadWaitSeconds = 0.3f;

        [Tooltip("연출이 시작하고 이 시간 동안은 Enter/Space 건너뛰기를 무시한다(골에 닿을 때 누르던 키가 바로 건너뛰지 않게)")]
        [Min(0f)] public float clearSkipArmSeconds = 0.2f;

        [Header("신호선 (버튼·스위치·레버 → 대상)")]
        [Tooltip("끄면 신호선을 아무것도 그리지 않는다. 에셋에 값이 없으면 켜짐")]
        public bool showSignalWires = true;

        [Tooltip("소스가 켜질 때 선이 소스에서 대상까지 차오르는 시간(초). 꺼질 때는 같은 시간으로 빠진다")]
        [Min(0f)] public float wireTravelSeconds = 0.4f;

        [Tooltip("선 두께(픽셀, 1칸=40픽셀). 짝수만 쓴다(2)")]
        [Min(2)] public int wireThicknessPx = 2;

        [Header("신호선 경로 비용 (타일 격자 A*)")]
        [Tooltip("지형(Ground) 칸 비용. 낮을수록 선이 지형 속으로 다닌다")]
        [Min(0.1f)] public float wireGroundCost = 1f;

        [Tooltip("빈 공간 칸 비용(지형 1 대 공중 8)")]
        [Min(0.1f)] public float wireAirCost = 8f;

        [Tooltip("바닥 윗면 바로 위 빈 칸(플레이어·오브젝트가 서는 칸)에 얹는 비용")]
        [Min(0f)] public float wireSurfaceExtraCost = 40f;

        [Tooltip("꺾을 때마다 붙는 벌점. 클수록 직선이 길게 나온다")]
        [Min(0f)] public float wireTurnPenalty = 3f;

        [Tooltip("지형 칸 안에서 선이 지나는 깊이(칸 윗면에서 아래로, 칸 단위)")]
        [Range(0.1f, 0.9f)] public float wireDepth = 0.45f;

        [Header("신호선 색")]
        [Tooltip("월드별 지형 색(월드 1·2·3). 꺼진 선의 홈 색은 이것보다 어둡게, 아래·오른쪽 테두리는 밝게 만든다")]
        public Color[] wireTerrainColors = {
            new Color(0.36f, 0.38f, 0.52f, 1f),
            new Color(0.45f, 0.38f, 0.28f, 1f),
            new Color(0.34f, 0.30f, 0.40f, 1f)
        };

        [Tooltip("공중 케이블 색(꺼진 상태). 어두운 외곽선이 붙는다")]
        public Color wireCableColor = new Color(0.62f, 0.64f, 0.70f, 1f);

        [Tooltip("노드·LED·공중 케이블 테두리 색(배경과 대비되는 어두운 색)")]
        public Color wireOutlineColor = new Color(0.04f, 0.05f, 0.10f, 0.95f);

        [Tooltip("대상 LED 꺼짐 색(어두운 남색)")]
        public Color wireLedOffColor = new Color(0.08f, 0.10f, 0.28f, 1f);

        [Tooltip("대상 LED 켜짐 색(초록)")]
        public Color wireLedOnColor = new Color(0.30f, 1.00f, 0.45f, 1f);

        [Tooltip("켜진 선 색을 소스 스프라이트에서 못 읽을 때 소스마다 돌려 쓰는 색 4쌍. lit=켜짐 색, pulse=차오르는 앞쪽 끝(dim은 쓰지 않는다)")]
        public WireColorSet[] wireColors = WireColorSet.Defaults();

        [Tooltip("선의 정렬 순서 = 씬 타일맵 렌더러 중 가장 앞쪽 값 + 이 값. 1이면 타일맵 바로 앞(지형 위에 새긴 것처럼). 공중 케이블은 이와 별개로 오브젝트 뒤에 둔다")]
        public int wireSortingOffset = 1;

        [Tooltip("서로 이 거리(칸) 안에 붙은 대상 조각은 한 묶음으로 보고 선 하나로 잇는다")]
        [Min(0f)] public float wireMergeGap = 1.5f;

        [Header("다중 스테이지 씬")]
        [Tooltip("LDY 흐름과 같은 일(루트 생성·플레이어 배치)을 하는 팀원 매니저 타입의 전체 이름. 런타임에서만 끈다")]
        public string[] conflictingManagerTypes = { "JJB.Script.Level.JJBLevelManager" };

        [Tooltip("위 타입을 못 찾았을 때 경고에 함께 보여 줄 비슷한 컴포넌트의 이름 조각")]
        public string similarManagerHint = "LevelManager";
    }
}
