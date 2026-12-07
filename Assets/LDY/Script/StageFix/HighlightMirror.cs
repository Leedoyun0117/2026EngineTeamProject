using System.Collections.Generic;
using UnityEngine;

namespace LDY.StageFix {
    // 안 보이는 부모(콜라이더만 있는 묶음)가 대상일 때 하이라이트를 보이는 자식 그림에 표시
    // TargetSelector_HTY는 대상 하나의 SpriteRenderer 머티리얼만 바꿔서 선택 중엔 자식에도 같은 머티리얼 적용
    public sealed class HighlightMirror : MonoBehaviour {
        private readonly List<SpriteRenderer> _children = new List<SpriteRenderer>();
        private readonly List<Material> _originals = new List<Material>();
        private TargetSelector_HTY _selector;
        private bool _mirroring;

        private void Awake() {
            foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true)) {
                if (sr.gameObject == gameObject)
                    continue;
                _children.Add(sr);
                _originals.Add(sr.sharedMaterial);
            }
        }

        public static bool NeedsMirror(GameObject target) {
            var own = target.GetComponent<SpriteRenderer>();
            var ownHidden = own == null || own.color.a < 0.05f;
            if (!ownHidden)
                return false;
            foreach (var sr in target.GetComponentsInChildren<SpriteRenderer>(true))
                if (sr.gameObject != target)
                    return true;
            return false;
        }

        private void LateUpdate() {
            if (_selector == null)
                _selector = FindFirstObjectByType<TargetSelector_HTY>();
            if (_selector == null)
                return;

            // 투명화 블록은 하얀 하이라이트 대신 점선 테두리
            var selected = _selector._currentTarget == transform && !TryGetComponent<OpacityObj_HTY>(out _);
            if (selected && _selector._outLineMat != null) {
                for (var i = 0; i < _children.Count; i++)
                    if (_children[i] != null)
                        _children[i].sharedMaterial = _selector._outLineMat;
                _mirroring = true;
            } else if (_mirroring) {
                Restore();
            }
        }

        private void OnDisable() => Restore();

        private void Restore() {
            for (var i = 0; i < _children.Count; i++)
                if (_children[i] != null)
                    _children[i].sharedMaterial = _originals[i];
            _mirroring = false;
        }
    }
}
