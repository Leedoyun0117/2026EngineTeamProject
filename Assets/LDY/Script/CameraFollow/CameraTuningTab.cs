#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using LDY.CameraFollow.Core;
using LDY.PlayerMotion;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;

namespace LDY.CameraFollow {
    // F2 창의 "카메라" 탭. 열려 있는 동안 데드존(초록)과 공중 추적 한계선(주황)을 화면에 그린다.
    public sealed class CameraTuningTab : ITuningTab {
        private static readonly Color DeadZoneColor = new Color(0.3f, 1f, 0.4f, 0.9f);
        private static readonly Color LimitColor = new Color(1f, 0.6f, 0.2f, 0.9f);
        private const float Line = 2f;

        private CameraFollowSettings _snapshotOf;
        private string _snapshot;
        private Vector2 _scroll;

        public string Title => "카메라";
        public float PanelWidth => 320f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install() => TuningTabs.Add(new CameraTuningTab());

        public void DrawPanel() {
            var follow = DeadZoneFollow.Active;
            var s = follow != null ? follow.Settings : CameraFollowSettings.Shared;
            if (_snapshotOf != s) {
                _snapshotOf = s;
                _snapshot = JsonUtility.ToJson(s);
            }

            _scroll = GUILayout.BeginScrollView(_scroll);
            GUILayout.Label(follow == null ? "DeadZoneFollow 없음(메뉴로 적용)" : $"카메라 {follow.name}");

            s.DeadZoneWidth = TuningGui.Slider("데드존 가로(칸)", s.DeadZoneWidth, 0f, 12f);
            s.DeadZoneHeight = TuningGui.Slider("데드존 세로(칸)", s.DeadZoneHeight, 0f, 8f);
            s.HorizontalSmoothTime = TuningGui.Slider("가로 추적(초)", s.HorizontalSmoothTime, 0f, 1.5f);
            s.VerticalSmoothTime = TuningGui.Slider("세로 추적(초)", s.VerticalSmoothTime, 0f, 1.5f);
            s.AirborneEscape = TuningGui.Slider("공중 추적(화면 높이 비율)", s.AirborneEscape, 0f, 0.5f);
            s.EdgeMargin = TuningGui.Slider("화면 가장자리 여유(칸)", s.EdgeMargin, 0f, 3f);
            s.MaxSpeed = TuningGui.Slider("최대 속도(칸/초)", s.MaxSpeed, 1f, 30f);
            s.SnapDistance = TuningGui.Slider("순간이동 판정(칸)", s.SnapDistance, 1f, 20f);
            s.PixelSnap = GUILayout.Toggle(s.PixelSnap, $"픽셀 스냅 (1/{s.PixelsPerUnit})");

            if (follow != null) {
                var view = follow.View;
                GUILayout.Label($"화면 {view.HalfWidth * 2f:0.0} × {view.Height:0.0}칸\n" +
                                $"공중 한계 ±{FocusRules.AirborneLimit(s.Tuning, view):0.00}칸\n" +
                                $"초점 {follow.Rig.Focus}  카메라 {follow.Rig.Output}");
                if (GUILayout.Button("즉시 맞춤"))
                    follow.Snap();
            }

            TuningGui.SaveRow(s, ref _snapshot);
            GUILayout.EndScrollView();
        }

        public void DrawScreen() {
            var follow = DeadZoneFollow.Active;
            var cam = Camera.main;
            if (follow == null || cam == null || !follow.Rig.HasState)
                return;

            var t = follow.Settings.Tuning;
            var focus = follow.Rig.Focus;
            var limit = FocusRules.AirborneLimit(t, follow.View);
            var zone = ScreenRect(cam, focus.X - t.HalfDeadZoneWidth, focus.Y - t.HalfDeadZoneHeight,
                focus.X + t.HalfDeadZoneWidth, focus.Y + t.HalfDeadZoneHeight);
            Outline(zone, DeadZoneColor);

            var top = ScreenRect(cam, focus.X - t.HalfDeadZoneWidth, focus.Y + limit, focus.X + t.HalfDeadZoneWidth, focus.Y + limit);
            var bottom = ScreenRect(cam, focus.X - t.HalfDeadZoneWidth, focus.Y - limit, focus.X + t.HalfDeadZoneWidth, focus.Y - limit);
            Fill(new Rect(top.x, top.y, top.width, Line), LimitColor);
            Fill(new Rect(bottom.x, bottom.y, bottom.width, Line), LimitColor);
        }

        private static Rect ScreenRect(Camera cam, float minX, float minY, float maxX, float maxY) {
            var a = cam.WorldToScreenPoint(new Vector3(minX, minY, 0f));
            var b = cam.WorldToScreenPoint(new Vector3(maxX, maxY, 0f));
            return Rect.MinMaxRect(a.x, Screen.height - b.y, b.x, Screen.height - a.y);
        }

        private static void Outline(Rect r, Color color) {
            Fill(new Rect(r.xMin, r.yMin, r.width, Line), color);
            Fill(new Rect(r.xMin, r.yMax - Line, r.width, Line), color);
            Fill(new Rect(r.xMin, r.yMin, Line, r.height), color);
            Fill(new Rect(r.xMax - Line, r.yMin, Line, r.height), color);
        }

        private static void Fill(Rect r, Color color) {
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }

    // F2 창의 "떨림" 탭. 걷는 중 플레이어가 화면에서 떨리는 원인을 플레이 중에 바로 비교한다.
    // 토글: 카메라 픽셀 스냅 / 플레이어 그림만 스냅 / 따라가는 중 플레이어 기준 스냅 / 보간 / Ortho 5·4.5 / Brain 업데이트.
    // 측정: 탭이 열려 있는 동안 렌더 직전(모든 LateUpdate 뒤)마다 몸 x, 보간 x, 그려진 x, 카메라 x, 화면 px를 기록한다.
    //   흔들림 = 같은 방향으로 걷는 중 화면 픽셀 변화의 방향이 바뀐 횟수. 0에 가까울수록 좋다.
    // 설정 에셋(CameraFollowSettings)을 바꾼 값은 플레이가 끝날 때 원래대로 돌린다. 나머지는 씬 인스턴스라 저절로 돌아간다.
    public sealed class JitterDiagnosticsTab : ITuningTab {
        private const int HistorySize = 300;
        private const int ShownRows = 12;
        private const float MovingSpeed = 0.1f;
        private const float VelocityStep = 0.01f;

        private static JitterDiagnosticsTab _instance;

        private readonly Sample[] _history = new Sample[HistorySize];
        private int _head;
        private int _count;
        private int _lastRecordedFrame = -1;
        private int _lastDrawFrame = -100;
        private Vector2 _scroll;
        private string _config = "";

        private bool _hasPrev;
        private Sample _prev;
        private int _lastDelta;
        private int _frames;
        private int _movingFrames;
        private float _movingTime;
        private int _pixelChanges;
        private int _reversals;
        private int _backSteps;
        private int _velocityChanges;
        private float _vxMin;
        private float _vxMax;

        private CameraFollowSettings _touched;
        private bool _origPixelSnap;
        private bool _origFollowSnap;
        private bool _changedPixelSnap;
        private bool _changedFollowSnap;

        public string Title => "떨림";
        public float PanelWidth => 400f;

        private readonly struct Sample {
            public readonly int Frame;
            public readonly float BodyX;
            public readonly float InterpX;
            public readonly float DrawnX;
            public readonly float CameraX;
            public readonly float ScreenX;
            public readonly int Pixel;
            public readonly float Vx;
            public readonly bool Grounded;

            public Sample(int frame, float bodyX, float interpX, float drawnX, float cameraX, float screenX, float vx,
                bool grounded) {
                Frame = frame;
                BodyX = bodyX;
                InterpX = interpX;
                DrawnX = drawnX;
                CameraX = cameraX;
                ScreenX = screenX;
                Pixel = Mathf.RoundToInt(screenX);
                Vx = vx;
                Grounded = grounded;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install() {
            if (_instance != null) {
                RenderPipelineManager.beginContextRendering -= _instance.Record;
                Application.quitting -= _instance.RestoreSettings;
            }

            _instance = new JitterDiagnosticsTab();
            _instance.ResetStats();
            RenderPipelineManager.beginContextRendering += _instance.Record;
            Application.quitting += _instance.RestoreSettings;
            TuningTabs.Add(_instance);
        }

        public void DrawScreen() { }

        public void DrawPanel() {
            _lastDrawFrame = Time.frameCount;
            var follow = DeadZoneFollow.Active;
            var settings = follow != null ? follow.Settings : CameraFollowSettings.Shared;
            var cam = Camera.main;
            var readout = MotionReadouts.Current;
            var body = readout != null ? readout.Body : null;
            var visual = PlayerVisuals.For(body);
            var brain = cam != null ? cam.GetComponent<CinemachineBrain>() : null;
            var vcam = follow != null ? follow.VirtualCamera as CinemachineCamera : null;

            _scroll = GUILayout.BeginScrollView(_scroll);

            GUILayout.Label("(a) 픽셀 스냅");
            var pixelSnap = GUILayout.Toggle(settings.PixelSnap, $" 카메라 픽셀 스냅 (1/{settings.PixelsPerUnit})");
            if (pixelSnap != settings.PixelSnap) {
                Remember(settings);
                settings.PixelSnap = pixelSnap;
                _changedPixelSnap = true;
            }

            if (visual != null)
                visual.PixelSnap = GUILayout.Toggle(visual.PixelSnap, " 플레이어 그림만 픽셀 스냅 [수정안 A]");
            else
                GUILayout.Label("  플레이어 그림(PlayerRenderer) 없음");

            var followSnap = GUILayout.Toggle(settings.FollowRelativeSnap, " 카메라: 따라가는 중 플레이어 기준 스냅 [수정안 B]");
            if (followSnap != settings.FollowRelativeSnap) {
                Remember(settings);
                settings.FollowRelativeSnap = followSnap;
                _changedFollowSnap = true;
            }

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            GUILayout.Label("(c) 보간", GUILayout.Width(70f));
            if (body != null) {
                if (GUILayout.Button("Interpolate")) body.interpolation = RigidbodyInterpolation2D.Interpolate;
                if (GUILayout.Button("None")) body.interpolation = RigidbodyInterpolation2D.None;
                GUILayout.Label(body.interpolation.ToString(), GUILayout.Width(80f));
            }
            else {
                GUILayout.Label("플레이어 없음");
            }

            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("(c) Brain", GUILayout.Width(70f));
            if (brain != null) {
                if (GUILayout.Button("Smart")) brain.UpdateMethod = CinemachineBrain.UpdateMethods.SmartUpdate;
                if (GUILayout.Button("Late")) brain.UpdateMethod = CinemachineBrain.UpdateMethods.LateUpdate;
                if (GUILayout.Button("Fixed")) brain.UpdateMethod = CinemachineBrain.UpdateMethods.FixedUpdate;
                GUILayout.Label(brain.UpdateMethod.ToString(), GUILayout.Width(80f));
            }
            else {
                GUILayout.Label("CinemachineBrain 없음");
            }

            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("(b) Ortho", GUILayout.Width(70f));
            if (vcam != null) {
                if (GUILayout.Button("5")) vcam.Lens.OrthographicSize = 5f;
                if (GUILayout.Button("4.5")) vcam.Lens.OrthographicSize = 4.5f;
                GUILayout.Label(vcam.Lens.OrthographicSize.ToString("0.###"), GUILayout.Width(80f));
            }
            else {
                GUILayout.Label("CinemachineCamera 없음");
            }

            GUILayout.EndHorizontal();

            if (cam != null && cam.orthographic) {
                var unitPx = Screen.height / (cam.orthographicSize * 2f);
                var artPx = unitPx / settings.PixelsPerUnit;
                var even = Mathf.Abs(artPx - Mathf.Round(artPx)) < 0.001f;
                GUILayout.Label($"화면 {Screen.width}×{Screen.height}  ortho {cam.orthographicSize:0.###}\n" +
                                $"1칸 = {unitPx:0.##}px, 그림 1px = 화면 {artPx:0.###}px " +
                                (even ? "(정수: 균일)" : "(정수 아님: 그림 픽셀 크기가 고르지 않음)"));
            }

            WatchConfig(settings, visual, body, brain, cam);
            DrawStats();
            GUILayout.EndScrollView();
        }

        private void DrawStats() {
            GUILayout.Space(4f);
            var rate = _movingTime > 0f ? _reversals / _movingTime : 0f;
            GUILayout.Label($"측정 {_frames}프레임, 걷는 중 {_movingFrames}프레임 ({_movingTime:0.0}초)\n" +
                            $"흔들림(화면 px 방향 반전) {_reversals}회  = {rate:0.0}회/초\n" +
                            $"역행(걷는 방향 반대로 움직인 프레임) {_backSteps}\n" +
                            $"화면 px 바뀐 프레임 {_pixelChanges}\n" +
                            $"(e)(f) 땅 위 vx 변동 {_velocityChanges}회, vx {Range(_vxMin, _vxMax)}");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("측정 초기화"))
                ResetStats();
            if (GUILayout.Button($"CSV 복사(최근 {_count})"))
                GUIUtility.systemCopyBuffer = Csv();
            GUILayout.EndHorizontal();

            GUILayout.Label("frame   몸x      보간x    그림x    카메라x  화면px  Δ");
            var rows = new StringBuilder();
            var shown = Math.Min(ShownRows, _count);
            for (var i = 0; i < shown; i++) {
                var s = At(i);
                var delta = i + 1 < _count ? (s.Pixel - At(i + 1).Pixel).ToString("+0;-0;0") : "";
                rows.Append(s.Frame % 100000).Append("  ")
                    .Append(s.BodyX.ToString("0.0000")).Append(' ')
                    .Append(s.InterpX.ToString("0.0000")).Append(' ')
                    .Append(s.DrawnX.ToString("0.0000")).Append(' ')
                    .Append(s.CameraX.ToString("0.0000")).Append("  ")
                    .Append(s.Pixel).Append("  ").Append(delta).Append('\n');
            }

            GUILayout.Label(rows.ToString());
        }

        private static string Range(float min, float max) =>
            min <= max ? $"{min:0.000} ~ {max:0.000}" : "-";

        // 0 = 가장 최근
        private Sample At(int back) => _history[(_head - 1 - back + HistorySize * 2) % HistorySize];

        // 토글이 바뀌면 측정을 새로 시작한다(설정별 숫자를 섞지 않게).
        private void WatchConfig(CameraFollowSettings s, IPlayerVisual visual, Rigidbody2D body, CinemachineBrain brain,
            Camera cam) {
            var config = $"{s.PixelSnap}|{s.FollowRelativeSnap}|{visual?.PixelSnap}|{(body != null ? body.interpolation.ToString() : "")}|" +
                         $"{(brain != null ? brain.UpdateMethod.ToString() : "")}|{(cam != null ? cam.orthographicSize : 0f)}";
            if (config == _config)
                return;
            _config = config;
            ResetStats();
        }

        private void Record(ScriptableRenderContext context, List<Camera> cameras) {
            if (!Application.isPlaying || Time.frameCount - _lastDrawFrame > 2 || _lastRecordedFrame == Time.frameCount)
                return;
            var cam = Camera.main;
            if (cam == null || cameras == null || !cameras.Contains(cam))
                return;
            var readout = MotionReadouts.Current;
            var body = readout != null ? readout.Body : null;
            if (body == null)
                return;

            _lastRecordedFrame = Time.frameCount;
            var visual = PlayerVisuals.For(body);
            var drawn = visual != null ? visual.DrawnPosition : body.transform.position;
            var screen = cam.WorldToScreenPoint(drawn);
            Add(new Sample(Time.frameCount, body.position.x, body.transform.position.x, drawn.x,
                cam.transform.position.x, screen.x, body.linearVelocity.x, readout.IsGrounded));
        }

        private void Add(Sample s) {
            _history[_head] = s;
            _head = (_head + 1) % HistorySize;
            _count = Math.Min(_count + 1, HistorySize);
            _frames++;

            if (_hasPrev) {
                var dir = Direction(s.Vx);
                if (dir != 0 && dir == Direction(_prev.Vx)) {
                    _movingFrames++;
                    _movingTime += Time.unscaledDeltaTime;
                    var d = s.Pixel - _prev.Pixel;
                    if (d != 0) {
                        _pixelChanges++;
                        if (Math.Sign(d) != dir) _backSteps++;
                        if (_lastDelta != 0 && Math.Sign(d) != Math.Sign(_lastDelta)) _reversals++;
                        _lastDelta = d;
                    }

                    if (s.Grounded && _prev.Grounded) {
                        if (Mathf.Abs(s.Vx - _prev.Vx) > VelocityStep) _velocityChanges++;
                        _vxMin = Mathf.Min(_vxMin, Mathf.Abs(s.Vx));
                        _vxMax = Mathf.Max(_vxMax, Mathf.Abs(s.Vx));
                    }
                }
                else {
                    _lastDelta = 0;
                }
            }

            _prev = s;
            _hasPrev = true;
        }

        private static int Direction(float vx) => Mathf.Abs(vx) > MovingSpeed ? Math.Sign(vx) : 0;

        private void ResetStats() {
            _hasPrev = false;
            _lastDelta = 0;
            _frames = 0;
            _movingFrames = 0;
            _movingTime = 0f;
            _pixelChanges = 0;
            _reversals = 0;
            _backSteps = 0;
            _velocityChanges = 0;
            _vxMin = float.MaxValue;
            _vxMax = float.MinValue;
            _count = 0;
            _head = 0;
        }

        private string Csv() {
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder("frame,body_x,interp_x,drawn_x,camera_x,screen_x,pixel,vx,grounded\n");
            for (var i = _count - 1; i >= 0; i--) {
                var s = At(i);
                sb.Append(s.Frame).Append(',')
                    .Append(s.BodyX.ToString("0.00000", inv)).Append(',')
                    .Append(s.InterpX.ToString("0.00000", inv)).Append(',')
                    .Append(s.DrawnX.ToString("0.00000", inv)).Append(',')
                    .Append(s.CameraX.ToString("0.00000", inv)).Append(',')
                    .Append(s.ScreenX.ToString("0.000", inv)).Append(',')
                    .Append(s.Pixel).Append(',')
                    .Append(s.Vx.ToString("0.0000", inv)).Append(',')
                    .Append(s.Grounded ? 1 : 0).Append('\n');
            }

            return sb.ToString();
        }

        private void Remember(CameraFollowSettings s) {
            if (_touched == s)
                return;
            RestoreSettings();
            _touched = s;
            _origPixelSnap = s.PixelSnap;
            _origFollowSnap = s.FollowRelativeSnap;
        }

        private void RestoreSettings() {
            if (_touched != null) {
                if (_changedPixelSnap) _touched.PixelSnap = _origPixelSnap;
                if (_changedFollowSnap) _touched.FollowRelativeSnap = _origFollowSnap;
            }

            _touched = null;
            _changedPixelSnap = false;
            _changedFollowSnap = false;
        }
    }
}
#endif
