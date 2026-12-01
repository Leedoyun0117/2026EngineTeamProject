#if UNITY_EDITOR || DEVELOPMENT_BUILD
using LDY.CameraFollow.Core;
using LDY.PlayerMotion;
using UnityEngine;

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
}
#endif
