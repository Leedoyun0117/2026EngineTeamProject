using LDY.Flow;
using LDY.Hud.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.Script {
    // 스테이지 경과 시간. 역할 두 가지:
    // 1) SceneFlow.Clock 진행: unscaled 기준, 스테이지 안 + 일시정지 메뉴 닫힘 + 정지(TimeFreeze) 없음 +
    //    전환·재시작 연출 아닐 때만. 스테이지 세션 시작 시 SceneFlow가 Clock을 0으로 리셋
    // 2) 왼쪽 위 Win95 작은 라벨 표시(스테이지 안에서만, 설정에서 끄면 숨김. 꺼도 시간은 셈)
    // 위치 근거: 오른쪽 위는 톱니(PauseHudButton), 위 가운데는 토스트·획득 배너, 아래는 작업표시줄·능력 칸·생각.txt라
    // HUD.prefab에서 왼쪽 위만 비어 있음. 런타임 1회 생성 + 씬 유지(씬·프리팹 수정 없음)
    public sealed class StageTimerHud : MonoBehaviour {
        private const float Width = 52f;
        private const float Height = 16f; // HUD 능력 칸(AbilitySlot)과 같은 높이
        private const float Margin = 4f;

        // 숫자 폭이 글자마다 달라 라벨이 떨려서 숫자만 6픽셀(글꼴 10 기준 0.6em) 고정폭
        // ':' '.'는 원래 폭 사용(벌어져 보이지 않게, MonoDigits)
        private const string Cell = "0.6em";

        // HUD 글자색(HudKeyHint.Ink)과 통일. UiSkin.text(순검정)는 HUD 옆에서 미세하게 튀었음
        private static readonly Color Ink = new Color32(0x10, 0x10, 0x18, 0xFF);

        private Canvas _canvas;
        private TextMeshProUGUI _text;
        private long _shownTenths = -1;
        private bool _built;

        public static StageTimerHud Instance { get; private set; }

        // 이번 시도 경과 시간(초). 스테이지 밖에선 마지막 시도 값 유지. 최고 기록 저장은 이 값 사용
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

        // 메뉴가 열리면 TimeFreeze도 걸리지만 메뉴 상태를 직접 한 번 더 확인
        private static bool ShouldRun(SceneFlow flow) {
            if (!flow.InStage || flow.StageEnding || flow.IsBusy) return false;
            if (TimeFreeze.IsFrozen) return false;
            var menu = PauseMenu.Instance;
            if (menu != null && menu.IsOpen) return false;
            // 재시작 후 TV 켜지는 동안은 화면이 어두워서 다 켜진 뒤부터 카운트
            return flow.Tv == null || flow.Tv.IsOpen;
        }

        private void SetVisible(bool visible) {
            if (_canvas != null && _canvas.gameObject.activeSelf != visible) _canvas.gameObject.SetActive(visible);
        }

        private bool EnsureBuilt(SceneFlow flow) {
            if (_built) return true;
            if (flow.Skin == null) return false;
            var ui = new UiFactory(flow.Skin);
            // 캔버스 배율은 HUD.prefab과 같은 규칙(640x360 기준, 가로세로 절반씩 맞춤)
            // 예전엔 정수 배율만 써서 해상도에 따라 HUD 칸과 크기가 달라졌음
            _canvas = UiFactory.CreateCanvas("StageTimerCanvas", 105, transform);
            // 누를 일 없는 라벨이라 뒤 UI 안 가리게 레이캐스트 끔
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
