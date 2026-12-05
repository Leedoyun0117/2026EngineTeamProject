using System.Collections.Generic;
using System.IO;
using System.Linq;
using LDY.FlowEditor;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LDY.StageImportEditor {
    // 열려 있는 Imported 씬 하나에 신호 연결 단계(SignalGroupLinker: door·중계, SignalFixedLinks: 1-5 고정 연결)만 다시 적용한다.
    // 영역을 채우지 않고(프리팹을 새로 놓거나 지우지 않음) 씬을 다시 임포트하지도 않는다. 이미 채워진 묶음(SignalGroup_*)과
    // 기존 "사라지는 블록_group"만 잇고, 아직 채워지지 않은 영역은 건너뛴다(Fill Imported Areas가 할 일).
    // 이미 다른 오브젝트가 들어 있는 door는 덮어쓰지 않는다. Dry Run은 아무것도 바꾸거나 저장하지 않는다.
    internal static class RelinkSignalsMenu {
        private const string Root = "LDY/Stage Import/";

        [MenuItem(Root + "Relink Signals In Open Scene (Dry Run)", priority = 24)]
        private static void DryRun() => Run(false);

        [MenuItem(Root + "Relink Signals In Open Scene (Apply)", priority = 25)]
        private static void Apply() {
            var scene = EditorSceneManager.GetActiveScene();
            if (!EditorUtility.DisplayDialog("Relink Signals In Open Scene",
                    $"열린 씬 '{scene.name}'의 스위치·버튼 door를 신호 묶음·중계에 다시 연결하고 씬을 저장한다.\n" +
                    "영역은 채우지 않고 씬을 다시 임포트하지도 않는다. 이미 찬 door는 덮어쓰지 않는다. 먼저 Dry Run을 확인했는지 확인한다.", "적용", "취소"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Run(true);
        }

        private static void Run(bool apply) {
            var scene = EditorSceneManager.GetActiveScene();
            var log = new FlowLog($"[Stage Import] Relink Signals ({(apply ? "Apply" : "Dry Run")})");
            if (!scene.IsValid() || !scene.path.StartsWith(ImportedScenes.Folder)) {
                log.Warn($"Imported 씬이 아님: '{scene.path}'. {ImportedScenes.Folder} 아래 씬을 열고 실행한다");
                log.Print();
                return;
            }

            var file = Path.GetFileName(scene.path);
            AreaBundleRules.TryStageId(file, out var stageId);
            var world = 1;
            foreach (var t in ImportedScenes.Find())
                if (t.ScenePath == scene.path) world = t.World;

            var markers = AreaFiller.Markers(scene);
            var bundles = markers.Count == 0 ? new Dictionary<GameObject, AreaBundle>()
                : AreaFillMenu.Bundles(markers, stageId, SignalGroupLinker.CountSources(scene), world);
            var reports = new List<AreaFillReport>();
            foreach (var marker in markers) {
                var cells = AreaFillRules.CellsOf(AreaFiller.RectsOf(marker));
                var report = AreaFiller.Plan(marker, cells, world, bundles[marker]);
                if (!report.UsesGroup) continue;
                var host = report.Shared && marker.transform.parent != null ? marker.transform.parent.gameObject : marker;
                report.Group = AreaFiller.FindGroup(host, report.GroupName);
                if (report.Group == null) {
                    log.Info($"  영역 '{marker.name}': 묶음 {report.GroupName}이 아직 없어 건너뜀(영역 채우기는 이 메뉴가 하지 않는다)");
                    continue;
                }

                reports.Add(report);
            }

            log.Info($"{file} (스테이지 {stageId ?? "?"}, 월드 {world})");
            var link = SignalGroupLinker.Run(scene, reports, apply, stageId);
            foreach (var pair in link.PerGroup) log.Info($"  {pair.Key}: {pair.Value}");
            foreach (var line in link.Extra) log.Info("  " + line);

            if (!apply) {
                log.Info("Dry Run: 씬은 바꾸거나 저장하지 않았다. Apply로 적용한다");
                log.Print();
                return;
            }

            if (link.Error != null) {
                log.Warn($"검증 실패, 저장하지 않음(메모리 변경은 씬을 다시 열어 버린다) — {link.Error}");
            }
            else if (!link.Changed) log.Info("변경 없음(저장 안 함)");
            else if (ImportedScenes.Save(scene)) log.Info("저장함");
            else log.Warn("저장 실패");

            log.Print();
        }
    }
}
