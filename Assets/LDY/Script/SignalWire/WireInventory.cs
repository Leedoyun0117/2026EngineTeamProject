using System.Collections.Generic;
using LDY.SignalWire.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.SignalWire {
    // 씬에서 소스→대상 연결을 모두 읽어 모은 결과. 그리기와 에디터 점검 메뉴가 같이 쓴다.
    public sealed class WireInventory {
        public readonly List<WireLink> Links = new List<WireLink>();
        public readonly List<string> Skipped = new List<string>();
        public readonly List<string> Excluded = new List<string>();
        public int SourcesSeen;
        public int RelayCount;
        public string StageId;

        public static WireInventory Scan(Scene scene, string stageId, IReadOnlyList<WireExclusionRule> rules = null) {
            rules = rules ?? WireExclusions.Default;
            var inventory = new WireInventory { StageId = stageId };
            var context = new WireContext(scene);
            var relays = new RelayExpansion(scene);
            inventory.RelayCount = relays.RelayCount;

            foreach (var behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
                if (behaviour == null || behaviour.gameObject.scene != scene) continue;
                var adapter = WireAdapters.Find(behaviour.GetType());
                if (adapter == null) continue;
                inventory.SourcesSeen++;

                if (!adapter.TryRead(behaviour, context, out var link, out var reason)) {
                    inventory.Skipped.Add(adapter.SourceKind + " '" + behaviour.name + "': " + reason);
                    continue;
                }

                relays.Apply(link);
                if (link.Targets.Count == 0 && link.FixedPoints.Count == 0) {
                    inventory.Skipped.Add(adapter.SourceKind + " '" + behaviour.name + "': 펼친 뒤 대상이 없음(" + string.Join("; ", link.Notes) + ")");
                    continue;
                }

                var kinds = new HashSet<string>();
                foreach (var target in link.Targets) kinds.UnionWith(TargetKindProbe.KindsOf(target));
                if (WireExclusions.IsExcluded(rules, stageId, link.SourceKind, kinds, out var why)) {
                    inventory.Excluded.Add(link.Describe() + " (" + why + ")");
                    continue;
                }

                inventory.Links.Add(link);
            }

            // 같은 소스가 항상 같은 색을 받도록 위치 순으로 정렬한다.
            inventory.Links.Sort((a, b) => {
                var pa = a.Source.transform.position;
                var pb = b.Source.transform.position;
                var c = pa.x.CompareTo(pb.x);
                return c != 0 ? c : pa.y.CompareTo(pb.y);
            });
            return inventory;
        }
    }
}
