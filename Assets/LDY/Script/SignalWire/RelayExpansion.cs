using System.Collections.Generic;
using LDY.SignalWire.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.SignalWire {
    // 임포터가 만든 신호 중계(LDY.StageImport.SignalRelay)를 대상으로 펼친다.
    // 중계 구조: 소스(버튼·스위치)의 door/receiver 필드에 빈 중계 오브젝트가 들어 있고, 소스가 그것을 끄면
    // 중계의 hideOnPress 묶음이 꺼지고 showOnPress 묶음이 켜진다. 그래서 선은 소스에서 이 두 묶음으로 잇는다.
    // 또 HTY NormalBtnofCanon이 열지 않는 문(StopBlack_HTY 표시가 붙은 것)은 대상에서 뺀다.
    internal sealed class RelayExpansion {
        public const string RelayType = "LDY.StageImport.SignalRelay";
        public const string StopBlackType = "StopBlack_HTY";

        private readonly Dictionary<int, GameObject> _byId = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, RelayTargets> _relays = new Dictionary<int, RelayTargets>();

        public int RelayCount => _relays.Count;

        public RelayExpansion(Scene scene) {
            foreach (var b in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
                if (b == null || b.gameObject.scene != scene || !ReflectField.IsType(b.GetType(), RelayType)) continue;
                ReflectField.TryGetField(b, "hideOnPress", out var hide);
                ReflectField.TryGetField(b, "showOnPress", out var show);
                _relays[b.gameObject.GetInstanceID()] = new RelayTargets(Ids(ReflectField.ToObjects(hide)), Ids(ReflectField.ToObjects(show)));
            }
        }

        private List<int> Ids(List<GameObject> objects) {
            var ids = new List<int>();
            foreach (var go in objects) {
                var id = go.GetInstanceID();
                _byId[id] = go;
                ids.Add(id);
            }

            return ids;
        }

        // link.Targets를 펼친 대상으로 바꾼다. 감시 대상(Watch)에는 원래 door 오브젝트(중계)도 남긴다(중계가 꺼지는 것이 작동 신호).
        public void Apply(WireLink link) {
            var direct = new List<int>();
            foreach (var go in link.Targets) {
                _byId[go.GetInstanceID()] = go;
                direct.Add(go.GetInstanceID());
            }

            var blocked = link.SourceKind == "CanonButton" ? StopBlacked(link.Targets) : null;
            var result = WireTargetExpander.Expand(direct, _relays, blocked, out var relays, out var removed);
            if (relays == 0 && removed == 0 && result.Count == link.Targets.Count) return;

            var originals = new List<GameObject>(link.Targets);
            link.Targets.Clear();
            foreach (var id in result) link.Targets.Add(_byId[id]);
            foreach (var go in link.Targets)
                if (!link.Watch.Contains(go))
                    link.Watch.Add(go);
            if (relays > 0) link.Notes.Add($"중계 {relays}개를 묶음으로 펼침(door {originals.Count}개 → 대상 {link.Targets.Count}개)");
            if (removed > 0) link.Notes.Add($"StopBlack 문 {removed}개 제외");
        }

        // 중계가 펼쳐진 안쪽 대상도 StopBlack을 검사해야 하므로 직접 대상과 중계 안 묶음을 모두 모은다.
        private HashSet<int> StopBlacked(IEnumerable<GameObject> direct) {
            var blocked = new HashSet<int>();
            var queue = new Queue<int>();
            foreach (var go in direct) queue.Enqueue(go.GetInstanceID());
            var seen = new HashSet<int>();
            while (queue.Count > 0) {
                var id = queue.Dequeue();
                if (!seen.Add(id)) continue;
                if (_relays.TryGetValue(id, out var relay)) {
                    foreach (var h in relay.Hide) queue.Enqueue(h);
                    foreach (var s in relay.Show) queue.Enqueue(s);
                    continue;
                }

                if (_byId.TryGetValue(id, out var target) && HasStopBlack(target)) blocked.Add(id);
            }

            return blocked;
        }

        private static bool HasStopBlack(GameObject go) {
            foreach (var b in go.GetComponents<MonoBehaviour>())
                if (b != null && ReflectField.IsType(b.GetType(), StopBlackType))
                    return true;
            return false;
        }
    }
}
