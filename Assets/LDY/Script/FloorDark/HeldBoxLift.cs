using System.Collections.Generic;
using UnityEngine;

namespace LDY.FloorDark {
    // 들고 있는 상자 그림만 어둠 판 위로(정렬 순서만 변경, 상자 코드·물리 유지)
    // 내려놓거나 컨트롤러가 꺼지면 원복. 그 사이 다른 코드가 값을 바꿨으면 손대지 않음
    internal sealed class HeldBoxLift {
        private struct Entry {
            public SpriteRenderer Renderer;
            public int Original;
            public int Lifted;
        }

        private readonly List<Entry> _entries = new List<Entry>();
        private readonly List<SpriteRenderer> _scratch = new List<SpriteRenderer>();
        private Rigidbody2D _body;

        public bool IsLifting => _body != null;

        // held 없으면 원복, 새 상자면 이전 것 원복 후 올림, 같은 상자면 스킵
        public void Apply(Rigidbody2D held, int liftedOrder) {
            if (held == null) {
                Restore();
                return;
            }

            if (held == _body)
                return;

            Restore();
            _body = held;
            held.GetComponentsInChildren(true, _scratch);
            foreach (var renderer in _scratch) {
                if (renderer == null || renderer.sortingOrder >= liftedOrder)
                    continue;

                _entries.Add(new Entry { Renderer = renderer, Original = renderer.sortingOrder, Lifted = liftedOrder });
                renderer.sortingOrder = liftedOrder;
            }

            _scratch.Clear();
        }

        public void Restore() {
            foreach (var entry in _entries) {
                if (entry.Renderer != null && entry.Renderer.sortingOrder == entry.Lifted)
                    entry.Renderer.sortingOrder = entry.Original;
            }

            _entries.Clear();
            _body = null;
        }
    }
}
