#if UNITY_EDITOR || DEVELOPMENT_BUILD
using LDY.Hud.Core;
using LDY.PlayerMotion;
using UnityEngine;

namespace LDY.Hud {
    // F2 창의 "능력 표시" 탭. 외곽선 색(능력별), 깜빡임 주기, 말풍선 높이, 히트스톱 길이 등을 바꾸고 SO에 저장한다.
    public sealed class AbilityCueTuningTab : ITuningTab {
        private static readonly AbilityId[] Abilities = { AbilityId.Pause, AbilityId.Cut, AbilityId.Drag, AbilityId.Alpha, AbilityId.Zoom };
        private static readonly string[] AbilityNames = { "일시정지", "잘라내기", "드래그", "투명도", "확대·축소" };

        private AbilityCueSettings _snapshotOf;
        private string _snapshot;
        private int _selected;
        private Vector2 _scroll;

        public string Title => "능력 표시";
        public float PanelWidth => 320f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install() => TuningTabs.Add(new AbilityCueTuningTab());

        public void DrawPanel() {
            var s = AbilityCueSettings.Shared;
            if (_snapshotOf != s) {
                _snapshotOf = s;
                _snapshot = JsonUtility.ToJson(s);
            }

            _scroll = GUILayout.BeginScrollView(_scroll);
            GUILayout.Label("외곽선 색");
            _selected = GUILayout.Toolbar(_selected, AbilityNames);
            var id = Abilities[_selected];
            var color = s.ColorOf(id);
            var edited = new Color(TuningGui.Slider("R", color.r, 0f, 1f), TuningGui.Slider("G", color.g, 0f, 1f),
                TuningGui.Slider("B", color.b, 0f, 1f), 1f);
            if (edited != color)
                s.SetColor(id, edited);
            DrawSwatch(edited);

            s.outlineWidth = Mathf.RoundToInt(TuningGui.Slider("외곽선 굵기(px)", s.outlineWidth, 1f, OutlineStyleRules.MaxWidth));
            s.selectedExtraWidth = Mathf.RoundToInt(TuningGui.Slider("선택 시 추가 굵기(px)", s.selectedExtraWidth, 0f, 2f));
            s.outlineStrength = TuningGui.Slider("색 진하기", s.outlineStrength, 0f, 1f);
            s.blinkPeriod = TuningGui.Slider("깜빡임 주기(초)", s.blinkPeriod, 0.1f, 3f);
            s.blinkMinBrightness = TuningGui.Slider("깜빡임 최저 밝기", s.blinkMinBrightness, 0f, 1f);
            s.outOfRangeAlpha = TuningGui.Slider("사거리 밖 불투명도", s.outOfRangeAlpha, 0f, 1f);
            s.bubbleHeight = Mathf.RoundToInt(TuningGui.Slider("말풍선 높이(px)", s.bubbleHeight, 0f, 16f));
            s.bobAmplitude = Mathf.RoundToInt(TuningGui.Slider("말풍선 흔들림(px)", s.bobAmplitude, 0f, 4f));
            s.bobPeriod = TuningGui.Slider("흔들림 주기(초)", s.bobPeriod, 0.2f, 3f);
            s.hitStopSeconds = TuningGui.Slider("히트스톱(초)", s.hitStopSeconds, 0f, 0.3f);
            s.flySeconds = TuningGui.Slider("아이콘 비행(초)", s.flySeconds, 0.05f, 1f);
            s.bannerSeconds = TuningGui.Slider("배너 표시(초)", s.bannerSeconds, 0.2f, 4f);
            s.hideHtyHighlight = GUILayout.Toggle(s.hideHtyHighlight, " 태영 쉐이더 하이라이트 끄기");

            GUILayout.Space(6f);
            GUILayout.Label("멈춤 표시");
            s.stopCueEnabled = GUILayout.Toggle(s.stopCueEnabled, " 멈춤 표시 켜기");
            s.stopCueIntensity = TuningGui.Slider("효과 강도", s.stopCueIntensity, 0f, 1f);
            s.stopTintColor = ColorRow("틴트(A=덧칠 세기)", s.stopTintColor, StopTintRules.MaxAlpha);
            s.stopRingColor = ColorRow("테두리·링", s.stopRingColor, 1f);
            s.stopRingMargin = Mathf.RoundToInt(TuningGui.Slider("테두리 간격(px)", s.stopRingMargin, 2f, 8f));
            s.marqueeStepSeconds = TuningGui.Slider("테두리 도는 간격(초)", s.marqueeStepSeconds, 0.02f, 0.3f);
            s.stopFlashSeconds = TuningGui.Slider("번쩍임(초)", s.stopFlashSeconds, 0f, StopCueMotion.MaxFlashSeconds);
            s.stopHitStopSeconds = TuningGui.Slider("멈춤 히트스톱(초)", s.stopHitStopSeconds, 0f, StopCueMotion.MaxHitStopSeconds);
            s.releaseDebrisCount = Mathf.RoundToInt(TuningGui.Slider("파편 개수", s.releaseDebrisCount, 0f, 24f));

            TuningGui.SaveRow(s, ref _snapshot);
            GUILayout.EndScrollView();
        }

        public void DrawScreen() { }

        // R·G·B(·알파) 슬라이더 한 묶음. 알파는 틴트 세기라 함께 조절한다.
        private static Color ColorRow(string label, Color color, float maxAlpha) {
            GUILayout.Label(label);
            return new Color(TuningGui.Slider("  R", color.r, 0f, 1f), TuningGui.Slider("  G", color.g, 0f, 1f),
                TuningGui.Slider("  B", color.b, 0f, 1f), TuningGui.Slider("  A", Mathf.Min(color.a, maxAlpha), 0f, maxAlpha));
        }

        private static void DrawSwatch(Color color) {
            var rect = GUILayoutUtility.GetRect(16f, 12f, GUILayout.ExpandWidth(true));
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
#endif
