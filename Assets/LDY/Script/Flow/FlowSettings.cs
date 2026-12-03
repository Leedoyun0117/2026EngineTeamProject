using UnityEngine;

namespace LDY.Flow {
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

        [Header("다중 스테이지 씬")]
        [Tooltip("LDY 흐름과 같은 일(루트 생성·플레이어 배치)을 하는 팀원 매니저 타입의 전체 이름. 런타임에서만 끈다")]
        public string[] conflictingManagerTypes = { "JJB.Script.Level.JJBLevelManager" };

        [Tooltip("위 타입을 못 찾았을 때 경고에 함께 보여 줄 비슷한 컴포넌트의 이름 조각")]
        public string similarManagerHint = "LevelManager";
    }
}
