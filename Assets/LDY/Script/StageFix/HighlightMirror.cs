using System.Collections.Generic;
using UnityEngine;

namespace LDY.StageFix {
    // 눈에 안 보이는 부모(콜라이더만 있는 묶음)가 일시정지·투명화 대상일 때, 하이라이트가 보이는 자식 그림에 나타나게 한다.
    // TargetSelector_HTY는 대상 한 개의 SpriteRenderer 머티리얼만 바꾸므로, 이 대상이 선택된 동안 자식 그림에 같은 머티리얼을 입힌다.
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

            // 투명화 블록은 하얀 하이라이트를 쓰지 않는다(점선 테두리).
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
