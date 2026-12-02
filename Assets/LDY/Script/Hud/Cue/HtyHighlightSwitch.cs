using UnityEngine;

namespace LDY.Hud {
    // 태영 TargetSelector_HTY의 외곽선 머티리얼(_outLineMat, 공개 필드)을 원래 머티리얼로 바꿔 끼워 하이라이트를 끈다.
    // 태영 코드는 고치지 않는다. 다시 켜거나 이 표시가 꺼지면 원래 값으로 돌린다.
    public sealed class HtyHighlightSwitch {
        private TargetSelector_HTY _selector;
        private Material _saved;
        private bool _hidden;

        public void Apply(TargetSelector_HTY selector, bool hide) {
            if (!ReferenceEquals(selector, _selector)) {
                Restore();
                _selector = selector;
            }

            if (_selector == null || hide == _hidden)
                return;

            if (hide)
                Hide();
            else
                Restore();
        }

        public void Restore() {
            if (_hidden && _selector != null) {
                _selector._outLineMat = _saved;
                var target = _selector._currentTarget;
                if (target != null && target.TryGetComponent<SpriteRenderer>(out var renderer) &&
                    renderer.sharedMaterial == _selector._originMat)
                    renderer.sharedMaterial = _saved;
            }

            _hidden = false;
            _saved = null;
        }

        private void Hide() {
            _saved = _selector._outLineMat;
            _selector._outLineMat = _selector._originMat;
            var target = _selector._currentTarget;
            if (target != null && target.TryGetComponent<SpriteRenderer>(out var renderer) && renderer.sharedMaterial == _saved)
                renderer.sharedMaterial = _selector._originMat;
            _hidden = true;
        }
    }
}
