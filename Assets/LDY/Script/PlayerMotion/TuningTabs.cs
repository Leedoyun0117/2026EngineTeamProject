#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using UnityEngine;

namespace LDY.PlayerMotion {
    // F2 조정 창에 다른 어셈블리가 탭을 붙이는 자리.
    public interface ITuningTab {
        string Title { get; }
        float PanelWidth { get; }
        void DrawPanel();
        void DrawScreen();
    }

    public static class TuningTabs {
        private static readonly List<ITuningTab> Items = new List<ITuningTab>();

        public static IReadOnlyList<ITuningTab> All => Items;

        // 도메인 리로드 없이 다시 실행해도 같은 제목 탭이 쌓이지 않게 바꿔 끼운다.
        public static void Add(ITuningTab tab) {
            Items.RemoveAll(t => t.Title == tab.Title);
            Items.Add(tab);
        }
    }

    public static class TuningGui {
        private const float LabelWidth = 150f;
        private const float ValueWidth = 48f;

        public static float Slider(string label, float value, float min, float max) {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(LabelWidth));
            value = GUILayout.HorizontalSlider(value, min, max);
            GUILayout.Label(value.ToString("0.00"), GUILayout.Width(ValueWidth));
            GUILayout.EndHorizontal();
            return value;
        }

        // 되돌리기 / SO에 저장 버튼 줄. snapshot은 마지막 저장 시점의 JSON.
        public static void SaveRow(ScriptableObject s, ref string snapshot) {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("되돌리기"))
                JsonUtility.FromJsonOverwrite(snapshot, s);
#if UNITY_EDITOR
            if (!UnityEditor.AssetDatabase.Contains(s))
                GUILayout.Label("설정 에셋 없음(메뉴로 생성)");
            else if (GUILayout.Button("SO에 저장")) {
                UnityEditor.EditorUtility.SetDirty(s);
                UnityEditor.AssetDatabase.SaveAssetIfDirty(s);
                snapshot = JsonUtility.ToJson(s);
            }
#else
            GUILayout.Label("빌드에서는 저장 안 됨");
#endif
            GUILayout.EndHorizontal();
        }
    }
}
#endif
