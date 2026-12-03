using LDY.Flow;
using LDY.Hud.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.Script {
    // 스테이지 경과 시간. 두 가지 일을 한다.
    // 1) SceneFlow.Clock을 흘린다: unscaled 시간으로, 스테이지 안에서 일시정지 메뉴가 닫혀 있고 정지(TimeFreeze)가 없고
    //    전환·재시작 연출 중이 아닐 때만. 스테이지 세션이 시작되면 SceneFlow가 Clock을 0으로 되돌린다.
    // 2) 왼쪽 위에 Win95 작은 라벨로 보여 준다(스테이지 안에서만, 설정에서 끄면 숨김. 꺼도 시간은 센다).
    // 위치 근거: 오른쪽 위는 메뉴 톱니(PauseHudButton), 위쪽 가운데는 토스트와 획득 배너, 아래는 작업표시줄·능력 칸·생각.txt라
    // HUD.prefab에서 왼쪽 위 구석만 비어 있다. 런타임에 한 번 만들어 씬을 넘어 남는다(씬·프리팹은 건드리지 않는다).
    public sealed class StageTimerHud : MonoBehaviour {
        private const float Width = 52f;
        private const float Height = 16f; // HUD 능력 칸(AbilitySlot)과 같은 높이
        private const float Margin = 4f;

        // 숫자 폭이 글자마다 달라 시간이 흐를 때 라벨이 떨리지 않도록 숫자만 한 칸 6픽셀(글꼴 크기 10 기준 0.6em)로 고정한다.
        // ':' '.'는 원래 폭을 써서 글자가 벌어져 보이지 않는다(MonoDigits).
        private const string Cell = "0.6em";

        // HUD 글자색(HudKeyHint.Ink)과 같은 색. UiSkin.text(순검정)와 미세하게 달라 HUD 옆에서 따로 놀았다.
        private static readonly Color Ink = new Color32(0x10, 0x10, 0x18, 0xFF);

        private Canvas _canvas;
        private TextMeshProUGUI _text;
        private long _shownTenths = -1;
        private bool _built;

        public static StageTimerHud Instance { get; private set; }

        // 이번 시도의 경과 시간(초). 스테이지 밖에서는 마지막 시도의 값이 남아 있다. 최고 기록 저장은 이 값을 읽으면 된다.
        public static double ElapsedSeconds => SceneFlow.Instance != null ? SceneFlow.Instance.ClockSeconds : 0d;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() {
            if (Instance != null) return;
            var go = new GameObject("[LDY StageTimer]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<StageTimerHud>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        private void Update() {
            var flow = SceneFlow.Instance;
            if (flow == null) {
                SetVisible(false);
                return;
            }

            flow.TickClock(Time.unscaledDeltaTime, ShouldRun(flow));

            var show = flow.InStage && StageTimerOption.Visible && EnsureBuilt(flow);
            SetVisible(show);
            if (!show) return;

            var tenths = flow.ClockTenths;
            if (tenths == _shownTenths) return;
            _shownTenths = tenths;
            _text.text = MonoDigits.Wrap(flow.ClockText, Cell);
        }

        // 흐르는 조건. 일시정지 메뉴가 열려 있으면 TimeFreeze도 걸려 있지만 메뉴 상태를 직접 한 번 더 본다.
        private static bool ShouldRun(SceneFlow flow) {
            if (!flow.InStage || flow.StageEnding || flow.IsBusy) return false;
            if (TimeFreeze.IsFrozen) return false;
            var menu = PauseMenu.Instance;
            if (menu != null && menu.IsOpen) return false;
            // 재시작 후 TV가 켜지는 동안은 화면이 아직 어두우니 다 켜진 뒤부터 센다
            return flow.Tv == null || flow.Tv.IsOpen;
        }

        private void SetVisible(bool visible) {
            if (_canvas != null && _canvas.gameObject.activeSelf != visible) _canvas.gameObject.SetActive(visible);
        }

        private bool EnsureBuilt(SceneFlow flow) {
            if (_built) return true;
            if (flow.Skin == null) return false;
            var ui = new UiFactory(flow.Skin);
            // 캔버스 배율은 HUD.prefab과 같은 규칙(640x360 기준, 가로세로 절반씩 맞춤)을 그대로 쓴다.
            // 예전에는 정수 배율만 써서 해상도에 따라 HUD 칸과 크기가 달라졌다.
            _canvas = UiFactory.CreateCanvas("StageTimerCanvas", 105, transform);
            // 라벨은 누를 일이 없다. 뒤의 UI를 가리지 않게 레이캐스트도 끈다.
            _canvas.GetComponent<GraphicRaycaster>().enabled = false;

            var field = ui.Sunken("Timer", _canvas.transform);
            field.raycastTarget = false;
            UiFactory.Place(field.rectTransform, Margin, Margin, Width, Height);
            _text = ui.NewText("Time", field.transform, "", Ink, TextAlignmentOptions.Center);
            _text.richText = true;
            UiFactory.Stretch(_text.rectTransform, 2f, 0f, 2f, 0f);
            _built = true;
            return true;
        }
    }
}
