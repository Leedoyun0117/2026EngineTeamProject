using System;
using System.Collections.Generic;
using System.Linq;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEngine;

namespace LDY.StageImportEditor {
    // 종류를 골라 Variant 만들기·Rebind를 실행하는 창.
    internal sealed class WorldObjectWindow : EditorWindow {
        private readonly HashSet<WorldObjectKind> _selected = new HashSet<WorldObjectKind>();
        private Vector2 _scroll;

        private void OnGUI() {
            EditorGUILayout.HelpBox("종류를 골라 Variant 만들기 → Rebind (Dry Run) → Rebind (Apply) 순서로 실행합니다. 빈칸(그림 없음)은 원본을 그대로 둡니다.", MessageType.Info);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (var info in WorldObjectMap.KindInfos) {
                var cells = WorldObjectMap.OfKind(info.Kind).ToList();
                var status = string.Join(" / ", cells.Select(c => $"{c.World}: {Short(c)}"));
                bool on = EditorGUILayout.ToggleLeft($"{info.Label} ({info.Kind})   {status}", _selected.Contains(info.Kind));
                if (on) _selected.Add(info.Kind); else _selected.Remove(info.Kind);
            }

            EditorGUILayout.EndScrollView();
            using (new EditorGUILayout.HorizontalScope()) {
                if (GUILayout.Button("모두")) foreach (var i in WorldObjectMap.KindInfos) _selected.Add(i.Kind);
                if (GUILayout.Button("없음")) _selected.Clear();
            }

            using (new EditorGUI.DisabledScope(_selected.Count == 0)) {
                Button("Create Variants", kinds => WorldObjectRunner.Create(kinds));
                Button("Rebind In Imported Scenes (Dry Run)", kinds => WorldObjectRunner.Rebind(kinds, apply: false));
                Button("Rebind In Imported Scenes (Apply)", kinds => WorldObjectRunner.Rebind(kinds, apply: true));
            }
        }

        private void Button(string label, Action<ICollection<WorldObjectKind>> run) {
            if (!GUILayout.Button(label)) return;
            var kinds = _selected.ToList();
            // 씬을 여닫는 작업이라 GUI 그리기가 끝난 뒤 실행한다.
            EditorApplication.delayCall += () => run(kinds);
        }

        private static string Short(WorldObjectCell cell) =>
            !WorldObjectAssets.ArtReady(cell) ? "빈칸" : WorldObjectAssets.VariantExists(cell) ? "연결" : "Variant 없음";
    }
}
