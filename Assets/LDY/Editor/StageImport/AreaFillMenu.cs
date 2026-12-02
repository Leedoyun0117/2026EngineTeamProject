using System.Collections.Generic;
using System.Linq;
using LDY.FlowEditor;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEngine;

namespace LDY.StageImportEditor {
    // Imported 씬의 "Imported Areas" 영역을 기믹 프리팹으로 채운다(AreaFiller). Dry Run은 씬을 열어 보기만 하고 저장하지 않는다.
    // Apply는 씬마다 채우고, 개수·프리팹·Receiver 목록을 검증한 뒤에만 저장한다. 다시 실행해도 같은 자리에는 더 놓지 않는다.
    internal static class AreaFillMenu {
        private const string Root = "LDY/Stage Import/";

        [MenuItem(Root + "Fill Imported Areas (Dry Run)", priority = 22)]
        private static void DryRun() => Run(false);

        [MenuItem(Root + "Fill Imported Areas (Apply)", priority = 23)]
        private static void Apply() {
            if (!EditorUtility.DisplayDialog("Fill Imported Areas",
                    "Imported 씬의 이름 붙은 영역(신호가 가면 나타남 등)에 기믹 프리팹을 놓고, 영역 이름표를 Scene 뷰 전용으로 바꾼 뒤 씬을 저장한다.\n" +
                    "영역 오브젝트는 지우지 않는다. 결과는 Console에 남는다.", "적용", "취소"))
                return;
            Run(true);
        }

        private static void Run(bool apply) {
            var log = new FlowLog($"[Stage Import] Fill Imported Areas ({(apply ? "Apply" : "Dry Run")})");
            int saved = 0, unchanged = 0, failed = 0;
            var ok = ImportedScenes.ForEach(ImportedScenes.Find(), (target, scene) => {
                var markers = AreaFiller.Markers(scene);
                if (markers.Count == 0) return;

                var lines = new List<string>();
                var doors = new List<GameObject>();
                var plannedDoors = 0;
                var changed = false;
                string error = null;
                foreach (var marker in markers) {
                    var cells = AreaFillRules.CellsOf(AreaFiller.RectsOf(marker));
                    var report = apply ? AreaFiller.Apply(marker, cells, target.World) : AreaFiller.Plan(marker, cells, target.World);
                    lines.Add(report.Describe(apply));
                    if (report.Error != null && error == null) error = marker.name + ": " + report.Error;
                    if (AreaFillRules.NeedsSignal(report.Kind)) {
                        plannedDoors += report.Pieces.Count;
                        doors.AddRange(report.Placed);
                    }

                    changed |= report.Changed;
                }

                string signal;
                if (apply) {
                    signal = SignalLink.Apply(scene, doors, out var linkChanged, out var linkError);
                    changed |= linkChanged;
                    if (linkError != null && error == null) error = linkError;
                }
                else {
                    signal = SignalLink.Describe(scene, plannedDoors);
                }

                log.Info($"{target.FileName} (월드 {target.World})");
                foreach (var line in lines) log.Info("  " + line);
                if (signal != null) log.Info("  " + signal);
                if (!apply) return;

                if (error != null) {
                    failed++;
                    log.Warn($"{target.FileName}: 검증 실패, 저장하지 않음 — {error}");
                    return;
                }

                if (!changed) {
                    unchanged++;
                    log.Info("  변경 없음(저장 안 함)");
                    return;
                }

                if (ImportedScenes.Save(scene)) saved++;
                else {
                    failed++;
                    log.Warn($"{target.FileName}: 저장 실패");
                }
            });

            if (!ok) log.Warn("열린 씬 저장을 취소해서 중단");
            else if (apply) log.Info($"저장 {saved}개, 변경 없음 {unchanged}개, 실패 {failed}개");
            else log.Info("Dry Run: 씬은 저장하지 않았다. Apply로 적용한다");
            log.Print();
        }
    }
}
