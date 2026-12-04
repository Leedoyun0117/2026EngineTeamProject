using System.Collections.Generic;
using LDY.SignalWire.Core;
using UnityEngine;

namespace LDY.SignalWire {
    // 대상 오브젝트(와 그 안의 모든 자식)가 제외 대상 종류인지 알아낸다. 컴포넌트 타입 이름과 오브젝트 이름 둘 다 본다.
    internal static class TargetKindProbe {
        private static readonly string[] RealNames = { "RealBlock", "진짜 블록", "진짜블록" };
        private static readonly string[] FakeNames = { "FakeBlock", "가짜 블록", "가짜블록" };
        private static readonly string[] DarkNames = { "DarkOnlyBlock", "어두울 때만", "어두울때만" };

        public static HashSet<string> KindsOf(GameObject root) {
            var kinds = new HashSet<string>();
            if (root == null) return kinds;
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) {
                var go = t.gameObject;
                var n = go.name;
                if (Matches(n, RealNames)) kinds.Add(WireKinds.RealBlock);
                if (Matches(n, FakeNames)) kinds.Add(WireKinds.FakeBlock);
                if (Matches(n, DarkNames)) kinds.Add(WireKinds.DarkOnlyBlock);

                foreach (var b in go.GetComponents<MonoBehaviour>()) {
                    if (b == null) continue;
                    var type = b.GetType();
                    if (ReflectField.IsType(type, WireTypeNames.DarkOnlyBlock)) kinds.Add(WireKinds.DarkOnlyBlock);
                    else if (ReflectField.IsType(type, WireTypeNames.Block)) {
                        if (ReflectField.TryGetField(b, "isReal", out var real) && real is bool isReal)
                            kinds.Add(isReal ? WireKinds.RealBlock : WireKinds.FakeBlock);
                        else kinds.Add(WireKinds.RealBlock); // 진짜/가짜를 모르면 둘 다 가린다
                    }
                    else if (ReflectField.IsType(type, WireTypeNames.BlockManager)) kinds.Add(WireKinds.BlockSwitch);
                }
            }

            return kinds;
        }

        private static bool Matches(string name, string[] needles) {
            foreach (var needle in needles)
                if (name.IndexOf(needle, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            return false;
        }
    }
}
