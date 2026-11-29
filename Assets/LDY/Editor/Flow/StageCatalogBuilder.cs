using System.Collections.Generic;
using System.Linq;
using LDY.Flow;
using LDY.Flow.Core;
using UnityEditor;
using UnityEngine;

namespace LDY.FlowEditor {
    // StagePlan으로 카탈로그 에셋을 갱신하고, 씬 연결·Ready/숨김은 StageCatalogSync 규칙으로 맞춘다. 썸네일은 그대로 둔다.
    internal static class StageCatalogBuilder {
        public static StageCatalog Build(FlowLog log) {
            FlowPaths.EnsureFolder(FlowPaths.Data);
            var catalog = AssetDatabase.LoadAssetAtPath<StageCatalog>(FlowPaths.Catalog);
            var created = catalog == null;
            if (created) {
                catalog = ScriptableObject.CreateInstance<StageCatalog>();
                AssetDatabase.CreateAsset(catalog, FlowPaths.Catalog);
            }

            SyncWorlds(catalog.EditableWorlds);
            SyncEntries(catalog.EditableEntries, log);
            StageCatalogSync.Run(catalog, true, log);
            EditorUtility.SetDirty(catalog);
            log.Info((created ? "만듦 " : "갱신 ") + FlowPaths.Catalog);
            return catalog;
        }

        private static void SyncWorlds(List<WorldEntry> worlds) {
            worlds.Clear();
            foreach (var plan in StagePlan.Worlds)
                worlds.Add(new WorldEntry { world = plan.World, displayName = plan.DisplayName, folderName = plan.FolderName });
        }

        private static void SyncEntries(List<StageEntry> entries, FlowLog log) {
            var old = entries.GroupBy(e => e.id).ToDictionary(g => g.Key, g => g.First());
            foreach (var stray in old.Keys.Except(StagePlan.Entries.Select(p => p.Id)))
                log.Warn($"기획에 없는 항목 {stray} 제거 (씬 {old[stray].scenePath})");

            entries.Clear();
            foreach (var plan in StagePlan.Entries) {
                var entry = old.TryGetValue(plan.Id, out var kept) ? kept : new StageEntry();
                entry.id = plan.Id;
                entry.world = plan.World;
                entry.number = plan.Number;
                entry.fileName = plan.FileName;
                entry.abilities = plan.Abilities.ToList();
                if (string.IsNullOrEmpty(entry.scenePath) && !entry.IsHidden) entry.state = StageReadiness.NotReady;
                entries.Add(entry);
            }
        }

        public static bool LinkScene(StageCatalog catalog, string id, SceneAsset scene, FlowLog log) {
            var entry = catalog.Find(id);
            if (entry == null) {
                log.Warn($"카탈로그에 {id}가 없어 씬을 연결하지 않았다");
                return false;
            }

            var path = AssetDatabase.GetAssetPath(scene);
            if (!string.IsNullOrEmpty(entry.scenePath) && entry.scenePath != path) {
                log.Warn($"{id}에 이미 {entry.scenePath}가 연결돼 있어 바꾸지 않았다");
                return false;
            }

            entry.sceneAsset = scene;
            entry.scenePath = path;
            entry.subRootName = "";
            entry.state = StageReadiness.Ready;
            EditorUtility.SetDirty(catalog);
            log.Info($"카탈로그 {id} -> {path} (Ready)");
            return true;
        }
    }
}
