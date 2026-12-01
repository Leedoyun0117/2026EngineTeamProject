using System;
using System.Collections.Generic;
using System.Linq;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEngine;

namespace LDY.StageImportEditor {
    // 월드 오브젝트 메뉴(모든 종류) + 종류를 골라 실행하는 창. 수동 실행 전용.
    internal static class WorldObjectMenu {
        private const string Root = "LDY/Objects/";

        public static ICollection<WorldObjectKind> AllKinds => WorldObjectMap.KindInfos.Select(i => i.Kind).ToList();

        [MenuItem(Root + "World Objects (Choose Kinds)...", priority = 50)]
        private static void OpenWindow() => EditorWindow.GetWindow<WorldObjectWindow>("World Objects");

        [MenuItem(Root + "Report World Object Table", priority = 51)]
        private static void Report() => WorldObjectRunner.Report();

        [MenuItem(Root + "Create World Object Variants", priority = 52)]
        private static void Create() => WorldObjectRunner.Create(AllKinds);

        [MenuItem(Root + "Rebind World Objects In Imported Scenes (Dry Run)", priority = 53)]
        private static void RebindDryRun() => WorldObjectRunner.Rebind(AllKinds, apply: false);

        [MenuItem(Root + "Rebind World Objects In Imported Scenes (Apply)", priority = 54)]
        private static void RebindApply() => WorldObjectRunner.Rebind(AllKinds, apply: true);
    }
}
