using System;
using System.IO;
using System.Text;
using LDY.FlowEditor;
using LDY.Stage;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.StageImportEditor {
    // 팀원 원본 프리팹이 없는 종류의 LDY 바탕 프리팹. 그림은 월드 Variant가 입힌다. 이미 있으면 건드리지 않는다(사람이 고쳤을 수 있음).
    internal static class WorldBasePrefabs {
        private const int SortingOrder = 4;   // 분홍 임시 블록과 같은 순서
        private const string GroundLayer = "Ground";
        private const string ButtonBoxType = "HES.Script.Object.ButtonBox, Assembly-CSharp";

        public static bool Ensure(WorldObjectKindInfo info, StringBuilder report) {
            var path = info.NewBasePath;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) {
                report.AppendLine($"  바탕 {path}: 있음 → 그대로");
                return true;
            }

            FlowPaths.EnsureFolder(Path.GetDirectoryName(path)?.Replace('\\', '/'));
            var preview = EditorSceneManager.NewPreviewScene();
            try {
                var root = new GameObject(Path.GetFileNameWithoutExtension(path));
                SceneManager.MoveGameObjectToScene(root, preview);
                root.AddComponent<SpriteRenderer>().sortingOrder = SortingOrder;
                if (!Build(info.Kind, root, report)) return false;
                PrefabUtility.SaveAsPrefabAsset(root, path, out var saved);
                report.AppendLine(saved ? $"  바탕 {path}: 만듦" : $"  ✗ 바탕 {path}: 저장 실패");
                return saved;
            } finally {
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        private static bool Build(WorldObjectKind kind, GameObject root, StringBuilder report) {
            switch (kind) {
                case WorldObjectKind.DarkOnlyBlock:
                    // 분홍 임시 블록(col solid)과 같이 막히는 블록. 숨김은 DarkOnlyBlock(ILightExposureReceiver)이 맡는다.
                    var ground = LayerMask.NameToLayer(GroundLayer);
                    if (ground >= 0) root.layer = ground;
                    root.AddComponent<BoxCollider2D>();
                    root.AddComponent<DarkOnlyBlock>();
                    return true;
                case WorldObjectKind.BoxButton:
                    // HES ButtonBox(Box 태그가 들어오면 receiver를 끄고, 나가면 켬). 팀원 스크립트는 붙이기만 한다.
                    var type = Type.GetType(ButtonBoxType);
                    if (type == null) { report.AppendLine($"  ✗ {ButtonBoxType} 타입을 찾지 못함 → 바탕을 만들지 않음"); return false; }
                    root.AddComponent<BoxCollider2D>().isTrigger = true;
                    root.AddComponent(type);
                    return true;
                default:
                    report.AppendLine($"  ✗ {kind}: 바탕 만드는 방법이 없음");
                    return false;
            }
        }
    }
}
