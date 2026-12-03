using System.Collections.Generic;
using UnityEngine;

namespace LDY.FloorDark {
    // 드래그로 들고 있는 상자의 그림만 어둠 판 위로 올린다(정렬 순서만 바꾼다. 상자 코드·물리는 그대로).
    // 내려놓거나 컨트롤러가 꺼지면 원래 값으로 되돌린다. 되돌릴 때 다른 코드가 그 사이 값을 바꿨다면 건드리지 않는다.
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

        // held가 없으면 되돌리고, 새 상자를 들면 이전 것을 되돌린 뒤 올린다. 같은 상자면 아무것도 하지 않는다.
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
