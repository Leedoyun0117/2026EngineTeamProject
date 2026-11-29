using System.Collections.Generic;
using UnityEngine;

namespace LDY.Hud.Adapters {
    // 플레이어 주변 원 안의 힌트 대상을 모은다. 등록 목록이 없는 팀원 컴포넌트라 호출자가 주기를 정해 부른다.
    internal sealed class HintTargetScanner {
        private const int BufferSize = 48;

        private readonly Collider2D[] _hits = new Collider2D[BufferSize];
        private readonly HashSet<Transform> _seen = new HashSet<Transform>();
        private ContactFilter2D _filter;

        public HintTargetScanner(LayerMask mask) {
            _filter = new ContactFilter2D { useLayerMask = true, layerMask = mask, useTriggers = true };
        }

        public void Scan(Vector2 center, float radius, List<HintTargetInfo> results) {
            results.Clear();
            _seen.Clear();
            var count = Physics2D.OverlapCircle(center, radius, _filter, _hits);
            for (var i = 0; i < count; i++) {
                if (!HintTargetReader.TryRead(_hits[i], out var info) || !_seen.Add(info.Target))
                    continue;
                results.Add(info);
            }
        }
    }
}
