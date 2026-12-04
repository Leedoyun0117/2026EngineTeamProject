using System;
using System.Collections.Generic;
using UnityEngine;

namespace LDY.SignalWire {
    // 소스가 작동 중인지 알려 준다. 만든 시점의 켜짐 상태와 달라지면 작동으로 보고, 되돌아오면 꺼진 것으로 본다.
    // 그래서 한 번 누르면 계속 켜지는 소스는 켜진 채로, 길게 누르기·상자 버튼은 꺼지면 다시 흐려진다.
    internal sealed class WireProbe {
        private readonly List<GameObject> _watch = new List<GameObject>();
        private readonly List<bool> _baseline = new List<bool>();
        private readonly Func<bool> _flag;

        public WireProbe(IEnumerable<GameObject> watch, Func<bool> flag) {
            foreach (var go in watch) {
                if (go == null) continue;
                _watch.Add(go);
                _baseline.Add(go.activeSelf);
            }

            _flag = flag;
        }

        public bool HasSignal => _watch.Count > 0 || _flag != null;

        public bool IsOn() {
            for (var i = 0; i < _watch.Count; i++) {
                // 파괴되었으면 작동한 것으로 본다.
                if (_watch[i] == null) return true;
                if (_watch[i].activeSelf != _baseline[i]) return true;
            }

            return _flag != null && _flag();
        }
    }
}
