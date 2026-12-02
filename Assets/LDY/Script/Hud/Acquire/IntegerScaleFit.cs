using LDY.Hud.Core;
using UnityEngine;

namespace LDY.Hud {
    // 캔버스 배율(640×360 기준)이 정수가 아닐 때 이 요소만 내림한 정수 배율로 보이게 한다. 글자·도트가 고르게 보인다.
    [RequireComponent(typeof(RectTransform))]
    public sealed class IntegerScaleFit : MonoBehaviour {
        private Canvas _canvas;
        private float _applied = -1f;

        private void LateUpdate() {
            if (_canvas == null) {
                var canvas = GetComponentInParent<Canvas>();
                _canvas = canvas != null ? canvas.rootCanvas : null;
                if (_canvas == null)
                    return;
            }

            var factor = _canvas.scaleFactor;
            if (Mathf.Approximately(factor, _applied))
                return;

            _applied = factor;
            var scale = IntegerScale.LocalScale(factor);
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
