using System.Collections.Generic;
using System.IO;
using System.Linq;
using LDY.Flow;
using LDY.Flow.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.FlowEditor {
    // 월드 1은 JJBLevel 안의 루트, 월드 2·3은 Imported 씬. 실제로 있는 것만 Ready, 나머지는 숨김.
    // id·월드·번호·파일 이름·썸네일·능력은 건드리지 않는다.
    internal static class StageCatalogSync {
        public const string SubRootScene = "Assets/JJB/JJBLevel.unity";
        public const string ImportedFolder = "Assets/LDY/Scenes/Imported";
        private const int SubRootWorld = 1;

        public static void Run(StageCatalog catalog, bool apply, FlowLog log) {
            if (catalog == null) {
                log.Warn("카탈로그 없음 " + FlowPaths.Catalog);
                return;
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode) {
                log.Warn("플레이 중에는 실행하지 않는다");
                return;
            }

            var roots = TransformNames(SubRootScene, log);
            var imported = AssetDatabase.FindAssets("t:Scene", new[] { ImportedFolder })
                .Select(AssetDatabase.GUIDToAssetPath).ToList();

            var changed = 0;
            foreach (var entry in catalog.EditableEntries) {
                var link = Decide(entry, roots, imported);
                var state = link.Ready ? StageReadiness.Ready : StageReadiness.Hidden;
                var same = entry.state == state && (entry.scenePath ?? "") == link.ScenePath &&
                           (entry.subRootName ?? "") == link.SubRootName;
                log.Info($"{entry.id}: {Describe(entry.state, entry.scenePath, entry.subRootName)} -> " +
                         $"{Describe(state, link.ScenePath, link.SubRootName)} ({link.Reason}){(same ? "" : "  [변경]")}");
                if (same) continue;
                changed++;
                if (apply) Assign(entry, state, link);
            }

            if (apply && changed > 0) {
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
            }

            log.Info(apply ? $"적용: {changed}개 항목 변경" : $"Dry Run: {changed}개 항목이 바뀔 예정 (Apply로 적용)");
        }

        private static StageLink Decide(StageEntry entry, ICollection<string> roots, IEnumerable<string> imported) =>
            entry.world == SubRootWorld
                ? StageLinkRule.ForSubRoot(SubRootScene, roots != null, StageLinkRule.SubRootName(entry.world, entry.number),
                    roots)
                : StageLinkRule.ForImported(entry.id, imported);

        private static void Assign(StageEntry entry, StageReadiness state, StageLink link) {
            entry.state = state;
            entry.scenePath = link.ScenePath;
            entry.subRootName = link.SubRootName;
            entry.sceneAsset = link.Ready ? AssetDatabase.LoadAssetAtPath<SceneAsset>(link.ScenePath) : null;
        }

        private static string Describe(StageReadiness state, string scene, string subRoot) {
            var where = string.IsNullOrEmpty(scene) ? "-" : Path.GetFileNameWithoutExtension(scene);
            return string.IsNullOrEmpty(subRoot) ? $"{state} {where}" : $"{state} {where}[{subRoot}]";
        }

        // 씬 안 모든 오브젝트 이름(런타임 SubStageRoots.Find와 같은 범위). 닫혀 있으면 잠깐 추가로 열고 저장 없이 닫는다.
        private static HashSet<string> TransformNames(string scenePath, FlowLog log) {
            if (!File.Exists(scenePath)) {
                log.Warn("씬 없음 " + scenePath);
                return null;
            }

            var scene = SceneManager.GetSceneByPath(scenePath);
            var openedHere = !scene.isLoaded;
            if (openedHere) scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            try {
                var names = new HashSet<string>();
                foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    names.Add(t.name);
                return names;
            }
            finally {
                if (openedHere) EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
