using LDY.Hud.Core;
using UnityEngine;

namespace LDY.Hud {
    // TargetSelector_HTY._outLineMat(공개 필드)을 _originMat으로 바꿔 끼워 하이라이트를 끔
    // 태영 코드 수정 없음. 켜진 동안 선택 대상 머티리얼을 감시해서
    //  - 이미 선택돼 있던 대상의 하이라이트(인스턴스 사본 포함)를 즉시 제거하고
    //  - HTY가 해제 때 _originMat(Sprite-Default)으로 덮어쓴 걸 기록해 둔 본래 머티리얼(Sprite-Lit-Default)로 복원
    // 프레임당 비용: sharedMaterial 참조 비교 1회. 대상·참조가 바뀔 때만 이름 비교
    public sealed class HtyHighlightSwitch {
        private const int PruneThreshold = 64;

        private readonly OriginalMaterialLedger<SpriteRenderer, Material> _ledger =
            new OriginalMaterialLedger<SpriteRenderer, Material>();

        private TargetSelector_HTY _selector;
        private Material _saved;
        private bool _hidden;
        private Transform _watchedTarget;
        private SpriteRenderer _watchedRenderer;
        private Material _lastSeen;
        private Transform _previousTarget;
        private SpriteRenderer _previousRenderer;

        public void Apply(TargetSelector_HTY selector, bool hide) {
            if (!ReferenceEquals(selector, _selector)) {
                Restore();
                _ledger.Clear();
                _selector = selector;
            }

            if (_selector == null)
                return;

            if (hide != _hidden) {
                if (hide)
                    Hide();
                else
                    Restore();
            }

            if (_hidden)
                Watch();
        }

        // 선택 전, HTY가 건드리기 전 값을 미리 기록
        public void Remember(SpriteRenderer renderer) {
            if (_selector == null || renderer == null)
                return;

            if (_ledger.Count > PruneThreshold)
                _ledger.Prune(key => key == null);
            _ledger.Remember(renderer, renderer.sharedMaterial, Classify(renderer.sharedMaterial));
        }

        public void Restore() {
            if (_hidden && _selector != null) {
                _selector._outLineMat = _saved;
                var target = _selector._currentTarget;
                if (target != null && target.TryGetComponent<SpriteRenderer>(out var renderer) &&
                    Classify(renderer.sharedMaterial) == HighlightMaterialKind.Default)
                    renderer.sharedMaterial = _saved;
            }

            _hidden = false;
            _saved = null;
            _watchedTarget = null;
            _watchedRenderer = null;
            _previousTarget = null;
            _previousRenderer = null;
            _lastSeen = null;
        }

        private void Hide() {
            _saved = _selector._outLineMat;
            _selector._outLineMat = _selector._originMat;
            _hidden = true;
            _watchedTarget = null;
            _lastSeen = null;
            Watch();
        }

        private void Watch() {
            var target = _selector._currentTarget;
            if (target != _watchedTarget) {
                _previousTarget = _watchedTarget;
                _previousRenderer = _watchedRenderer;
                _watchedTarget = target;
                _watchedRenderer = target != null ? target.GetComponent<SpriteRenderer>() : null;
                _lastSeen = null;
                Repair(_previousRenderer);
            }

            var renderer = _watchedRenderer;
            if (renderer == null)
                return;

            var current = renderer.sharedMaterial;
            if (ReferenceEquals(current, _lastSeen))
                return;

            Repair(renderer);
            _lastSeen = renderer.sharedMaterial;
        }

        private void Repair(SpriteRenderer renderer) {
            if (renderer == null)
                return;

            var current = renderer.sharedMaterial;
            var kind = Classify(current);
            if (kind == HighlightMaterialKind.Other) {
                _ledger.Remember(renderer, current, kind);
                return;
            }

            if (!HighlightMaterialRules.NeedsRepair(kind, _hidden))
                return;

            if (_ledger.TryGet(renderer, out var original) && original != null)
                renderer.sharedMaterial = original;
            else if (kind == HighlightMaterialKind.Highlight)
                renderer.sharedMaterial = _selector._originMat;
        }

        private HighlightMaterialKind Classify(Material material) {
            if (material == null || _selector == null)
                return HighlightMaterialKind.Other;

            // 끄는 동안 _outLineMat이 _originMat으로 바뀌어 있으니 하이라이트 비교는 저장해 둔 원래 값으로
            var highlight = _hidden ? _saved : _selector._outLineMat;
            var origin = _selector._originMat;
            return HighlightMaterialRules.Classify(material.name, ShaderName(material),
                highlight != null ? highlight.name : null, ShaderName(highlight),
                origin != null ? origin.name : null, ShaderName(origin));
        }

        private static string ShaderName(Material material) =>
            material != null && material.shader != null ? material.shader.name : null;
    }
}
