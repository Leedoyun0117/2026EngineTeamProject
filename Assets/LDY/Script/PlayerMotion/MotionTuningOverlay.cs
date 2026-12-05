#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using LDY.PlayerMotion.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LDY.PlayerMotion {
    // 에디터·개발 빌드 전용. F2로 켜고 끈다.
    public sealed class MotionTuningOverlay : MonoBehaviour {
        private const float ButtonWidth = 70f;
        private const float PanelGap = 8f;

        private readonly ContactProbe _probe = new ContactProbe();
        private readonly HashSet<ITuningTab> _openTabs = new HashSet<ITuningTab>();
        private bool _visible;
        private bool _panelOpen;
        private bool _contactOpen;
        private Vector2 _scroll;
        private Vector2 _contactScroll;
        private string _snapshot;
        private PlayerMoveSettings _snapshotOf;
        private GUIStyle _hud;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install() {
            var go = new GameObject(nameof(MotionTuningOverlay)) { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            go.AddComponent<MotionTuningOverlay>();
        }

        // 다른 코드가 읽기만 한다(예: F2 창이 켜져 있으면 OS 마우스 포인터를 보이게).
        public static bool IsVisible { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => IsVisible = false;

        private void Update() {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f2Key.wasPressedThisFrame)
                _visible = !_visible;
            IsVisible = _visible;
        }

        private void OnDestroy() => IsVisible = false;

        private void FixedUpdate() {
            _probe.Sample(MotionReadouts.Current);
        }

        private void OnGUI() {
            if (!_visible)
                return;

            var readout = MotionReadouts.Current;
            _hud ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleLeft, fontSize = 12 };
            var line = readout == null
                ? "플레이어 없음"
                : $"vx {readout.Velocity.x,6:0.00}  vy {readout.Velocity.y,6:0.00}  땅 {(readout.IsGrounded ? "O" : "X")}";
            GUI.Box(new Rect(8f, 8f, 240f, 22f), line, _hud);

            if (GUI.Button(new Rect(252f, 8f, ButtonWidth, 22f), _panelOpen ? "닫기" : "조정"))
                _panelOpen = !_panelOpen;

            if (GUI.Button(new Rect(326f, 8f, ButtonWidth, 22f), _contactOpen ? "접촉 닫기" : "접촉"))
                _contactOpen = !_contactOpen;

            var buttonX = 400f;
            foreach (var tab in TuningTabs.All) {
                var open = _openTabs.Contains(tab);
                if (GUI.Button(new Rect(buttonX, 8f, ButtonWidth, 22f), open ? tab.Title + " 닫기" : tab.Title)) {
                    if (open) _openTabs.Remove(tab);
                    else _openTabs.Add(tab);
                }

                buttonX += ButtonWidth + 4f;
            }

            var x = 8f;
            if (_panelOpen && readout != null && readout.Settings != null) {
                DrawPanel(readout.Settings, x);
                x += 300f + PanelGap;
            }

            if (_contactOpen) {
                DrawContactPanel(x);
                x += 470f + PanelGap;
            }

            foreach (var tab in TuningTabs.All) {
                if (!_openTabs.Contains(tab))
                    continue;
                tab.DrawScreen();
                GUILayout.BeginArea(new Rect(x, 34f, tab.PanelWidth, Mathf.Min(Screen.height - 42f, 560f)), GUI.skin.box);
                tab.DrawPanel();
                GUILayout.EndArea();
                x += tab.PanelWidth + PanelGap;
            }
        }

        private void DrawContactPanel(float x) {
            GUILayout.BeginArea(new Rect(x, 34f, 470f, Mathf.Min(Screen.height - 42f, 460f)), GUI.skin.box);
            GUILayout.Label($"프레임(물리 스텝) 간 y 변화 {_probe.DeltaY:+0.0000;-0.0000;0.0000}\n" +
                            $"몸 y {_probe.BodyY:0.0000}   표시 y {_probe.RenderY:0.0000}   차이 {_probe.RenderY - _probe.BodyY:+0.0000;-0.0000;0.0000}");
            _probe.PauseOnLift = GUILayout.Toggle(_probe.PauseOnLift,
                $"뜨면 일시정지 (땅에 있다가 점프 없이 Δy > {ContactProbe.LiftThreshold})");

            _contactScroll = GUILayout.BeginScrollView(_contactScroll);
            GUILayout.Label("접촉 중 (트리거 제외)");
            GUILayout.Label(_probe.Contacts.Count == 0 ? "  없음" : "  " + string.Join("\n  ", _probe.Contacts));

            GUILayout.BeginHorizontal();
            GUILayout.Label($"뜸 기록 {_probe.Events.Count}개 (최신 위)");
            if (GUILayout.Button("지우기", GUILayout.Width(60f)))
                _probe.ClearEvents();
            GUILayout.EndHorizontal();
            foreach (var e in _probe.Events)
                GUILayout.Label(e);

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawPanel(PlayerMoveSettings s, float x) {
            if (_snapshotOf != s) {
                _snapshotOf = s;
                _snapshot = JsonUtility.ToJson(s);
            }

            GUILayout.BeginArea(new Rect(x, 34f, 300f, Mathf.Min(Screen.height - 42f, 560f)), GUI.skin.box);
            _scroll = GUILayout.BeginScrollView(_scroll);

            s.MaxSpeed = Slider("최대 속도(칸/초)", s.MaxSpeed, 1f, 12f);
            s.AccelTime = Slider("가속 시간(초)", s.AccelTime, 0f, 0.5f);
            s.DecelTime = Slider("감속 시간(초)", s.DecelTime, 0f, 0.5f);
            s.AirAccelMultiplier = Slider("공중 가속 배율", s.AirAccelMultiplier, 0f, 1f);
            s.JumpHeight = Slider("점프 높이(칸)", s.JumpHeight, 0.5f, 6f);
            s.TimeToApex = Slider("최고점까지(초)", s.TimeToApex, 0.1f, 1f);
            s.JumpCutMultiplier = Slider("일찍 뗄 때 상승 배율", s.JumpCutMultiplier, 0.1f, 1f);
            s.FallGravityMultiplier = Slider("하강 중력 배율", s.FallGravityMultiplier, 1f, 4f);
            s.MaxFallSpeed = Slider("최대 낙하(칸/초)", s.MaxFallSpeed, 4f, 30f);
            s.ApexGravityMultiplier = Slider("최고점 중력 배율", s.ApexGravityMultiplier, 0.1f, 1f);
            s.ApexSpeedThreshold = Slider("최고점 판정 속도", s.ApexSpeedThreshold, 0f, 5f);
            s.CoyoteTime = Slider("코요테(초)", s.CoyoteTime, 0f, 0.3f);
            s.JumpBufferTime = Slider("점프 버퍼(초)", s.JumpBufferTime, 0f, 0.3f);

            var t = s.Tuning;
            var launch = t.Launch;
            GUILayout.Label($"중력 {launch.Gravity:0.0}  점프 속도 {launch.Velocity:0.00}\n" +
                            $"평지 점프 거리 약 {JumpPhysics.FlatJumpDistance(t):0.00}칸");

            TuningGui.SaveRow(s, ref _snapshot);

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private static float Slider(string label, float value, float min, float max) =>
            TuningGui.Slider(label, value, min, max);
    }
}
#endif
