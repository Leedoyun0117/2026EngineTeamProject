#if UNITY_EDITOR || DEVELOPMENT_BUILD
using LDY.PlayerMotion;
using UnityEngine;

namespace LDY.Crt {
    // F2 창의 "CRT" 탭. 켜기/끄기(F4와 같음)와 세기, 챕터 색감.
    public sealed class CrtTuningTab : ITuningTab {
        private CrtSettings _snapshotOf;
        private string _snapshot;
        private Vector2 _scroll;

        public string Title => "CRT";
        public float PanelWidth => 340f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install() => TuningTabs.Add(new CrtTuningTab());

        public void DrawScreen() { }

        public void DrawPanel() {
            var s = CrtSettings.Shared;
            if (_snapshotOf != s) {
                _snapshotOf = s;
                _snapshot = JsonUtility.ToJson(s);
            }

            _scroll = GUILayout.BeginScrollView(_scroll);

            var on = GUILayout.Toggle(s.Enabled, $"CRT 켜짐 ({CrtRuntime.ToggleKey})");
            if (on != s.Enabled) {
                CrtSettings.RuntimeOff = !on;
                if (on) s.Enabled = true;
            }

            if (!s.ConfigEnabled)
                GUILayout.Label("설정 에셋의 Enabled가 꺼져 있음(SO에서 켜야 함)");

            s.ScanlineIntensity = TuningGui.Slider("스캔라인 세기", s.ScanlineIntensity, 0f, 0.5f);
            s.ScanlineCount = Mathf.Round(TuningGui.Slider("스캔라인 줄 수", s.ScanlineCount, 90f, 720f));
            s.VignetteIntensity = TuningGui.Slider("비네팅 세기", s.VignetteIntensity, 0f, 0.6f);
            s.VignetteSoftness = TuningGui.Slider("비네팅 부드러움", s.VignetteSoftness, 0.1f, 1f);
            s.ColorBleed = TuningGui.Slider("색 번짐", s.ColorBleed, 0f, 0.5f);

            GUILayout.Space(6f);
            s.GradeEnabled = GUILayout.Toggle(s.GradeEnabled, "챕터 색감 보정");
            var chapter = CrtRuntime.Chapter;
            var g = CrtRuntime.Grade;
            GUILayout.Label($"현재 챕터 {(chapter == 0 ? "없음(스테이지 밖)" : chapter.ToString())}\n" +
                            $"채도 {g.saturation:0.00}  대비 {g.contrast:0.00}  틴트 {g.tintStrength:0.00}");

            var grades = s.ChapterGrades;
            for (var i = 0; grades != null && i < grades.Length; i++) {
                var grade = grades[i];
                GUILayout.Label($"챕터 {i + 1}");
                grade.saturation = TuningGui.Slider("  채도", grade.saturation, 0f, 2f);
                grade.contrast = TuningGui.Slider("  대비", grade.contrast, 0.5f, 1.5f);
                grade.tintStrength = TuningGui.Slider("  틴트 세기", grade.tintStrength, 0f, 0.5f);
                grades[i] = grade;
            }

            TuningGui.SaveRow(s, ref _snapshot);
            GUILayout.EndScrollView();
        }
    }
}
#endif
