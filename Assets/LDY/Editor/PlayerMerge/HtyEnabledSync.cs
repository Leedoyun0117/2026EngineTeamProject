using LDY.PlayerMerge;
using UnityEditor;
using UnityEngine;

namespace LDY.Script {
    // 최종 플레이어(PlayerMerged)의 B(태영) 부품 켜짐/꺼짐만 B 원본 값으로 맞춘다. 다른 값은 건드리지 않는다.
    // "1. Build Final Player"를 다시 돌리면 팀원이 최종본에 직접 고친 값까지 B·A 값으로 되돌아갈 수 있어서 따로 둔다.
    // B 원본(Main/02.Prefabs/Player/Player.prefab)은 읽기만 한다.
    internal static class HtyEnabledSync {
        private const string Root = "LDY/Player/Merge/";
        private const string Title = "[PlayerMerge] Sync HTY On-Off";

        [MenuItem(Root + "4. Sync HTY On-Off (Dry Run)")]
        private static void DryRun() => Run(false);

        [MenuItem(Root + "5. Sync HTY On-Off (Apply)")]
        private static void Apply() => Run(true);

        private static void Run(bool apply) {
            var log = new MergeLog();
            using var hty = PrefabContents.Open(PlayerPrefabPaths.Hty, log);
            using var final = PrefabContents.Open(PlayerPrefabPaths.Final, log);
            if (hty == null || final == null) {
                log.Print(Title, false);
                return;
            }

            var map = new HierarchyMap(hty.Root.transform, final.Root.transform);
            var changed = 0;
            foreach (var typeName in PlayerParts.HtyRootComponents) {
                var source = ComponentNames.Find(hty.Root, typeName);
                var target = ComponentNames.Find(final.Root, typeName);
                if (source == null || target == null) {
                    log.Notes.Add($"{typeName}: {(source == null ? "B" : "최종본")}에 없어 건너뜀");
                    continue;
                }

                if (EnabledStateCopier.Copy(source, target, $"B→{typeName}", log, apply)) changed++;
            }

            foreach (var name in PlayerParts.HtyChildren) {
                var child = hty.Root.transform.Find(name);
                if (child == null) {
                    log.Notes.Add($"B에 {name} 자식이 없어 건너뜀");
                    continue;
                }

                foreach (var component in child.GetComponentsInChildren<Component>(true)) {
                    if (component == null || component is Transform) continue;
                    var target = (Component)map.Resolve(component);
                    var label = $"B→{HierarchyPaths.Relative(hty.Root.transform, component.transform)}.{component.GetType().Name}";
                    if (target == null) {
                        log.Notes.Add($"{label}: 최종본에서 짝을 찾지 못함");
                        continue;
                    }

                    if (EnabledStateCopier.Copy(component, target, label, log, apply)) changed++;
                }
            }

            if (apply && changed > 0) {
                final.Save();
                AssetDatabase.SaveAssets();
            }

            if (!apply && changed > 0)
                log.Notes.Add($"Dry Run: 위 {changed}개는 아직 바꾸지 않았다. 5. Sync HTY On-Off (Apply)로 저장한다");
            log.Print(apply ? Title + " (Apply)" : Title + " (Dry Run)", true);
        }
    }
}
