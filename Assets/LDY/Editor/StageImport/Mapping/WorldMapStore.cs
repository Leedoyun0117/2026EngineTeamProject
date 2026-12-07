using System.Collections.Generic;
using LDY.FlowEditor;
using LDY.Stage;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace LDY.StageImportEditor {
    // 없거나 빠진 키는 기본값으로 채우고 기존 항목은 유지
    internal static class WorldMapStore {
        public const int FirstWorld = 1;

        public static StageTileMap Ensure(int world, FlowLog log) {
            var path = StageImportPaths.WorldMap(world);
            var map = AssetDatabase.LoadAssetAtPath<StageTileMap>(path);
            if (map == null) {
                FlowPaths.EnsureFolder(StageImportPaths.Data);
                map = ScriptableObject.CreateInstance<StageTileMap>();
                AssetDatabase.CreateAsset(map, path);
                log.Info("대응표 만듦 " + path);
            }

            var entries = new List<StageTileMap.Entry>(map.Entries);
            var added = AddMissing(entries, world, log);
            added += UpgradePlaceholderGround(entries, world, log);
            added += UpgradePlaceholderBox(entries, world, log);
            if (added > 0) {
                map.SetEntries(entries);
                EditorUtility.SetDirty(map);
                AssetDatabase.SaveAssets();
                log.Info($"대응표 {path}에 키 {added}개 추가");
            }

            return map;
        }

        public static TileBase FirstWorldTile(string key, FlowLog log) =>
            Ensure(FirstWorld, log).TryGet(key, out var entry) ? entry.tile : null;

        private static int AddMissing(List<StageTileMap.Entry> entries, int world, FlowLog log) {
            var keys = new HashSet<string>();
            foreach (var entry in entries) keys.Add(entry.key);
            var before = entries.Count;

            foreach (var (key, layer) in WorldMapSeed.TileKeys)
                if (keys.Add(key))
                    entries.Add(TileEntry(key, SeedTile(key, world, log), layer));
            foreach (var deco in ToolKeys.Decorations)
                if (keys.Add(deco))
                    entries.Add(TileEntry(deco, null, TileLayerKind.Decoration));
            var filled = 0;
            foreach (var seed in WorldMapSeed.Prefabs(world))
                if (keys.Add(seed.Key))
                    entries.Add(PrefabEntry(seed));
                else if (seed.Key == CustomBlockSeed.PistonName)
                    filled += FillEmptyPrefab(entries, seed, log);

            var pickups = new PickupCatalogLookup();
            foreach (var ability in ToolKeys.Abilities) {
                var seed = WorldMapSeed.Pickup(ability, pickups.PrefabNameOf(ability));
                if (keys.Add(seed.Key)) entries.Add(PrefabEntry(seed));
            }

            return entries.Count - before + filled;
        }

        // 대응표 항목이 피스톤 프리팹보다 먼저 생겨 비어 있으면 채움. 직접 지정한 프리팹은 유지
        private static int FillEmptyPrefab(List<StageTileMap.Entry> entries, SeedPrefab seed, FlowLog log) {
            for (var i = 0; i < entries.Count; i++) {
                var entry = entries[i];
                if (entry.key != seed.Key || entry.kind != EntryKind.Prefab || entry.prefab != null) continue;
                var prefab = FirstExisting(seed.Candidates);
                if (prefab == null) return 0;
                entry.prefab = prefab;
                entries[i] = entry;
                log.Info($"빈 항목 '{seed.Key}'에 {prefab.name} 채움");
                return 1;
            }

            return 0;
        }

        // 월드 지형 룰타일 나오기 전에 임시로 넣은 1월드 지형만 교체. 직접 지정한 타일은 유지
        private static int UpgradePlaceholderGround(List<StageTileMap.Entry> entries, int world, FlowLog log) {
            if (world == FirstWorld) return 0;
            var ground = WorldGroundTile.For(world, log);
            var placeholder = FirstWorldTile(ToolKeys.Ground, log);
            if (ground == null || ground == placeholder) return 0;

            for (var i = 0; i < entries.Count; i++) {
                var entry = entries[i];
                if (entry.key != ToolKeys.Ground || entry.kind != EntryKind.Tile) continue;
                if (entry.tile != null && entry.tile != placeholder) return 0;
                entry.tile = ground;
                entries[i] = entry;
                log.Info($"월드 {world} 지형을 {ground.name}로 바꿈");
                return 1;
            }

            return 0;
        }

        // 기존 대응표의 "box" 항목만 월드 Variant로 업그레이드(다른 키·땅 유지, 대응표 없으면 생성 안 함)
        // apply=false면 로그만 남기고 저장 안 함. 변경(예정) 항목 수 반환
        public static int UpgradeBoxOnly(int world, bool apply, FlowLog log) {
            var path = StageImportPaths.WorldMap(world);
            var map = AssetDatabase.LoadAssetAtPath<StageTileMap>(path);
            if (map == null) { log.Warn($"{path}: 대응표 없음 → 건너뜀 (만들지 않음)"); return 0; }

            var entries = new List<StageTileMap.Entry>(map.Entries);
            string before = BoxPrefabPath(entries);
            int changed = UpgradePlaceholderBox(entries, world, log);
            if (changed == 0) {
                log.Info($"{path}: box = {before ?? "(항목 없음)"} → 바꿀 것 없음" +
                         (before != null && !WorldBoxMap.IsPlaceholder(before) ? " (직접 지정한 프리팹이라 유지)" : ""));
                return 0;
            }

            if (!apply) { log.Info($"{path}: box {before} → {BoxPrefabPath(entries)} 예정 (Dry Run, 저장 안 함)"); return changed; }
            map.SetEntries(entries);
            EditorUtility.SetDirty(map);
            AssetDatabase.SaveAssets();
            var saved = AssetDatabase.LoadAssetAtPath<StageTileMap>(path);
            log.Info($"{path}: box {before} → {BoxPrefabPath(new List<StageTileMap.Entry>(saved.Entries))} 저장");
            return changed;
        }

        private static string BoxPrefabPath(List<StageTileMap.Entry> entries) {
            foreach (var e in entries)
                if (e.key == WorldMapSeed.BoxKey && e.kind == EntryKind.Prefab)
                    return e.prefab != null ? AssetDatabase.GetAssetPath(e.prefab) : "None";
            return null;
        }

        // "box"가 기본값(Main/Box, Main/BoxStage2 등)일 때만 월드 Variant로. 직접 지정한 프리팹은 유지
        private static int UpgradePlaceholderBox(List<StageTileMap.Entry> entries, int world, FlowLog log) {
            var path = WorldBoxMap.PathFor(world, out var fellBack);
            if (fellBack) log.Warn($"월드 {world}의 상자 매핑이 없어 {path}로 대체");
            var variant = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (variant == null) {
                log.Warn($"월드 {world} 상자 Variant가 아직 없음: {path} → 'LDY/Objects/Create World Box Variants' 먼저 실행");
                return 0;
            }

            for (var i = 0; i < entries.Count; i++) {
                var entry = entries[i];
                if (entry.key != WorldMapSeed.BoxKey || entry.kind != EntryKind.Prefab) continue;
                var current = entry.prefab != null ? AssetDatabase.GetAssetPath(entry.prefab) : null;
                if (entry.prefab == variant || !WorldBoxMap.IsPlaceholder(current)) return 0;
                entry.prefab = variant;
                entries[i] = entry;
                log.Info($"월드 {world} 상자를 {(current ?? "None")} → {variant.name}로 바꿈");
                return 1;
            }

            return 0;
        }

        private static TileBase SeedTile(string key, int world, FlowLog log) {
            if (world != FirstWorld)
                return (key == ToolKeys.Ground ? WorldGroundTile.For(world, log) : null) ?? FirstWorldTile(key, log);
            var legacy = AssetDatabase.LoadAssetAtPath<StageTileMap>(StageImportPaths.LegacyTileMap);
            return legacy != null && legacy.TryGet(key, out var entry) ? entry.tile : null;
        }

        private static StageTileMap.Entry TileEntry(string key, TileBase tile, TileLayerKind layer) =>
            new StageTileMap.Entry { key = key, kind = EntryKind.Tile, tile = tile, tileLayer = layer };

        private static StageTileMap.Entry PrefabEntry(SeedPrefab seed) =>
            new StageTileMap.Entry {
                key = seed.Key, kind = EntryKind.Prefab, prefab = FirstExisting(seed.Candidates), cluster = seed.Cluster,
                fixedSize = Vector2Int.one
            };

        private static GameObject FirstExisting(IReadOnlyList<string> candidates) {
            foreach (var path in candidates) {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null) return prefab;
            }

            return null;
        }
    }
}
