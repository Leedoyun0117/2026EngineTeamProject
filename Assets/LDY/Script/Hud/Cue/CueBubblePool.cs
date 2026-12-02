using System.Collections.Generic;
using UnityEngine;

namespace LDY.Hud {
    // 프리팹 안 비활성 템플릿을 복제해 쓰는 말풍선 풀.
    public sealed class CueBubblePool : MonoBehaviour {
        [SerializeField] private CueBubbleView template;

        private readonly List<CueBubbleView> _items = new List<CueBubbleView>();

        public CueBubbleView Get(int index) {
            if (template == null)
                return null;

            while (_items.Count <= index) {
                var item = Instantiate(template, template.transform.parent);
                item.name = $"{template.name} {_items.Count}";
                _items.Add(item);
            }

            return _items[index];
        }

        public void HideFrom(int index) {
            for (var i = index; i < _items.Count; i++)
                _items[i].Hide();
        }
    }
}
