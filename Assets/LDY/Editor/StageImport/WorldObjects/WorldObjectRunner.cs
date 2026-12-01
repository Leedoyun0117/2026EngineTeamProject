using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEngine;

namespace LDY.StageImportEditor {
    // 메뉴·창이 부르는 세 가지 일: 표 보고, Variant 만들기, Imported 씬 Rebind. 실제 작업은 역할별 클래스가 한다.
    internal static class WorldObjectRunner {
        private const string Tag = "[WorldObject]";

        public static void Report() {
            var sb = new StringBuilder($"{Tag} 월드 오브젝트 표\n");
            foreach (var cell in WorldObjectMap.All) {
                sb.AppendLine($"  {WorldObjectMap.Info(cell.Kind).Label} | 월드 {cell.World} | {WorldObjectAssets.Status(cell)} | {cell.VariantPath} (바탕 {cell.BasePath})");
                foreach (var part in cell.Parts)
                    sb.AppendLine($"      {part.Label}: {part.ArtPath} | {Frame(part)} | 피벗 {part.Pivot}, {part.Fit}");
            }

            Debug.Log(sb.ToString());
        }

        private static string Frame(WorldPartSpec part) =>
            part.LoopTag != null ? $"반복 '{part.LoopTag}'" : part.StillTag != null ? $"정지 '{part.StillTag}'" : $"정지 {part.SpriteName ?? "(한 장)"}";

        // ---------- Variant 만들기 ----------

        public static void Create(ICollection<WorldObjectKind> kinds) {
            var report = new StringBuilder($"{Tag} Create World Object Variants ({Kinds(kinds)})\n");
            var cells = WorldObjectMap.All.Where(c => kinds.Contains(c.Kind)).ToList();
            var ready = cells.Where(WorldObjectAssets.ArtReady).ToList();
            foreach (var blank in cells.Except(ready))
                report.AppendLine($"  빈칸 → 원본 유지: {WorldObjectMap.Info(blank.Kind).Label} 월드 {blank.World} ({WorldObjectAssets.Status(blank)})");

            var plan = WorldArtImport.Plan(ready, report);
            if (plan.ToFix.Count > 0 && !EditorUtility.DisplayDialog("월드 오브젝트 그림 PPU·피벗",
                    $"다음 그림을 PPU {WorldArtImport.CellPpu}·표의 피벗으로 바꿉니다:\n\n" + string.Join("\n", plan.ToFix) +
                    "\n\n같은 그림을 쓰는 다른 프리팹은 그림 크기·위치가 달라질 수 있습니다(콘솔 보고에 목록).", "적용", "취소")) return;
            WorldArtImport.Apply(plan, report);

            bool ok = true;
            foreach (var cell in ready) {
                if (cell.ArtPaths.Any(plan.Blocked.Contains)) {
                    report.AppendLine($"\n== {cell}: 중단 — 그림 PPU·피벗을 맞추지 못함 (위 보고 참고)");
                    ok = false;
                    continue;
                }

                ok &= WorldVariantBuilder.Build(cell, report);
            }

            AssetDatabase.SaveAssets();
            report.AppendLine(ok ? $"\n결과: 성공 (Variant {ready.Count}개, 빈칸 {cells.Count - ready.Count}개)" : "\n결과: 일부 실패 (위 '중단'·'✗' 참고)");
            if (ok) Debug.Log(report.ToString()); else Debug.LogError(report.ToString());
        }

        // ---------- Imported 씬 Rebind ----------

        public static void Rebind(ICollection<WorldObjectKind> kinds, bool apply) {
            var scenes = ImportedScenes.Find();
            if (scenes.Count == 0) { Debug.Log($"{Tag} 대상 씬 없음"); return; }
            var missing = WorldObjectMap.All.Where(c => kinds.Contains(c.Kind) && WorldObjectAssets.ArtReady(c) && !WorldObjectAssets.VariantExists(c)).ToList();
            if (missing.Count > 0) {
                Debug.LogError($"{Tag} 그림은 있는데 Variant가 없음 → 'Create World Object Variants' 먼저 실행:\n" +
                               string.Join("\n", missing.Select(c => $"  {c}: {c.VariantPath}")));
                return;
            }

            if (apply && !EditorUtility.DisplayDialog("월드 오브젝트 Variant 교체",
                    $"LDY Imported 씬에서 다음 종류의 원본 인스턴스·분홍 임시 블록을 월드 Variant로 바꾸고, 검증을 통과한 씬만 저장합니다.\n\n{Kinds(kinds)}\n\n" +
                    string.Join("\n", scenes.Select(s => s.ScenePath)), "적용", "취소")) return;

            var report = new StringBuilder(apply ? $"{Tag} Rebind World Objects (Apply) — {Kinds(kinds)}\n"
                : $"{Tag} Rebind World Objects (Dry Run, 메모리에서 교체·검증만, 저장 안 함) — {Kinds(kinds)}\n");
            var failures = new List<string>();
            int total = 0;
            bool ran = ImportedScenes.ForEach(scenes, (target, scene) => {
                var lines = WorldSceneRebinder.Process(target, scene, kinds, out int changed, out string error);
                string result;
                if (error != null) {
                    failures.Add(target.ScenePath + " — " + error);
                    result = "✗ 저장 안 함";
                } else if (changed == 0) result = "변경 없음";
                else if (!apply) result = $"✓ {changed}개 검증 통과 (시뮬레이션)";
                else result = ImportedScenes.Save(scene) ? $"✓ {changed}개 저장" : "✗ SaveScene 실패";
                if (apply && error == null && changed > 0 && result.StartsWith("✗")) failures.Add(target.ScenePath + " — SaveScene 실패");
                total += error == null ? changed : 0;
                report.AppendLine($"  {target.FileName}: {result}");
                foreach (var line in lines) report.AppendLine("      " + line);
            });
            if (!ran) return;

            report.AppendLine();
            report.AppendLine(failures.Count == 0
                ? $"결과: {(apply ? "성공" : "모든 씬 검증 통과 (저장 안 함)")}, {total}개"
                : $"결과: 실패 {failures.Count}/{scenes.Count}씬 (실패 씬은 저장 안 함)\n" + string.Join("\n", failures.Select(f => "  ✗ " + f)));
            AppendBlank(report, kinds);
            AppendTeamScenes(report, kinds);
            if (failures.Count == 0) Debug.Log(report.ToString()); else Debug.LogError(report.ToString());
        }

        private static void AppendBlank(StringBuilder report, ICollection<WorldObjectKind> kinds) {
            var blank = WorldObjectMap.All.Where(c => kinds.Contains(c.Kind) && !WorldObjectAssets.ArtReady(c)).ToList();
            if (blank.Count == 0) return;
            report.AppendLine("\n[빈칸 — 원본(또는 분홍) 유지]");
            foreach (var c in blank) report.AppendLine($"  {WorldObjectMap.Info(c.Kind).Label} 월드 {c.World}: {string.Join(", ", c.ArtPaths)}");
        }

        // 팀원 씬은 고치지 않고, 바꿀 원본을 쓰는 곳만 알린다.
        private static void AppendTeamScenes(StringBuilder report, ICollection<WorldObjectKind> kinds) {
            var guids = WorldObjectMap.All.Where(c => kinds.Contains(c.Kind) && !c.BasePath.StartsWith("Assets/LDY/"))
                .Select(c => c.BasePath).Distinct().Select(p => (p, guid: AssetDatabase.AssetPathToGUID(p))).ToList();
            report.AppendLine("\n[팀원 씬 — 원본 사용 중, 수정 안 함]");
            var root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            foreach (var g in AssetDatabase.FindAssets("t:Scene", new[] { "Assets" })) {
                var path = AssetDatabase.GUIDToAssetPath(g);
                if (path.StartsWith("Assets/LDY/")) continue;
                string text;
                try { text = File.ReadAllText(Path.Combine(root, path)); } catch (IOException) { continue; }
                var used = guids.Where(x => !string.IsNullOrEmpty(x.guid) && text.Contains(x.guid)).Select(x => Path.GetFileName(x.p)).ToList();
                if (used.Count > 0) report.AppendLine($"  {path}: {string.Join(", ", used)}");
            }
        }

        private static string Kinds(ICollection<WorldObjectKind> kinds) =>
            kinds.Count == WorldObjectMap.KindInfos.Count ? "모든 종류" : string.Join(", ", kinds);
    }
}
