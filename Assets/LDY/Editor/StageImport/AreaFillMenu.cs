using System.Collections.Generic;
using System.Linq;
using LDY.FlowEditor;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEngine;

namespace LDY.StageImportEditor {
    // Imported 씬의 "Imported Areas"를 기믹 프리팹으로 채움(AreaFiller). Dry Run은 열어서 보기만, 저장 안 함
    // Apply는 개수·프리팹·묶음 초기 상태·door 연결 검증을 통과한 씬만 저장. 재실행해도 같은 자리엔 중복 배치 안 함
    // 신호 블록·버튼 문은 SignalGroup_{영역} 부모로 묶어 가장 가까운 스위치·버튼 door에 연결(SignalGroupLinker). 이미 찬 door는 유지
    internal static class AreaFillMenu {
        private const string Root = "LDY/Stage Import/";

        [MenuItem(Root + "Fill Imported Areas (Dry Run)", priority = 22)]
        private static void DryRun() => Run(false);

        [MenuItem(Root + "Fill Imported Areas (Apply)", priority = 23)]
        private static void Apply() {
            if (!EditorUtility.DisplayDialog("Fill Imported Areas",
                    "Imported 씬의 이름 붙은 영역(신호가 가면 나타남 등)에 기믹 프리팹을 놓고, 영역 이름표를 Scene 뷰 전용으로 바꾼 뒤 씬을 저장한다.\n" +
                    "나타남 영역은 신호 중계(SignalRelay)를 거쳐 가장 가까운 버튼에 연결한다. 먼저 Dry Run으로 버튼 이름·위치를 확인했는지 확인한다.\n" +
                    "영역 오브젝트는 지우지 않는다. 결과는 Console에 남는다.", "적용", "취소"))
                return;
            Run(true);
        }

        // 영역별 묶음 부모 이름 + (부모 공유 시) 다른 영역들 자리 이름. 규칙은 AreaBundleRules
        internal static Dictionary<GameObject, AreaBundle> Bundles(List<GameObject> markers, string stageId, int sourceCount, int world) {
            var inputs = markers.Select(m => new AreaBundleInput(m.name, AreaFiller.AreaName(m), AreaFiller.KindOf(m))).ToList();
            var names = AreaBundleRules.GroupNames(inputs, stageId, sourceCount);
            var pieceNames = markers.ToDictionary(m => m, m => {
                var kind = AreaFiller.KindOf(m);
                var cells = AreaFillRules.CellsOf(AreaFiller.RectsOf(m));
                return AreaFillRules.Pieces(kind, cells).Select(p => AreaFillRules.PieceName(kind, p)).ToList();
            });
            var result = new Dictionary<GameObject, AreaBundle>();
            foreach (var m in markers) {
                var group = names[m.name];
                var bundle = new AreaBundle { GroupName = group, Shared = AreaBundleRules.IsShared(group, m.name) };
                if (bundle.Shared)
                    foreach (var other in markers.Where(o => o != m && names[o.name] == group))
                        bundle.Siblings.UnionWith(pieceNames[other]);
                result[m] = bundle;
            }

            return result;
        }

        private static void Run(bool apply) {
            var log = new FlowLog($"[Stage Import] Fill Imported Areas ({(apply ? "Apply" : "Dry Run")})");
            int saved = 0, unchanged = 0, failed = 0;
            var ok = ImportedScenes.ForEach(ImportedScenes.Find(), (target, scene) => {
                var markers = AreaFiller.Markers(scene);
                if (markers.Count == 0) return;

                var reports = new List<AreaFillReport>();
                var changed = false;
                string error = null;
                AreaBundleRules.TryStageId(target.FileName, out var stageId);
                var bundles = Bundles(markers, stageId, SignalGroupLinker.CountSources(scene), target.World);
                foreach (var marker in markers) {
                    var cells = AreaFillRules.CellsOf(AreaFiller.RectsOf(marker));
                    var report = apply ? AreaFiller.Apply(marker, cells, target.World, bundles[marker]) : AreaFiller.Plan(marker, cells, target.World, bundles[marker]);
                    reports.Add(report);
                    if (report.Error != null && error == null) error = marker.name + ": " + report.Error;
                    changed |= report.Changed;
                }

                var link = SignalGroupLinker.Run(scene, reports, apply, stageId);
                changed |= link.Changed;
                if (link.Error != null && error == null) error = link.Error;

                log.Info($"{target.FileName} (월드 {target.World})");
                foreach (var report in reports) {
                    log.Info("  " + report.Describe(apply));
                    if (report.GroupName != null && link.PerGroup.TryGetValue(report.GroupName, out var line)) log.Info("    " + line);
                }

                foreach (var line in link.Extra) log.Info("  " + line);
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
