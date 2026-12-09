using System.Collections;
using LDY.StageFix;
using UnityEngine;

namespace LDY.BoxButton {
    // 상자 전용 버튼 보조 표시(작동 판정과 무관)
    // - 버튼 그림 위 2px에 반투명 상자 아이콘(8x8px), 상자로 눌리면 숨김
    // - 플레이어·복제체가 올라오면 그림이 1px 0.15초 눌렸다 복귀하는 거절 모션
    // 원래 렌더러는 눌림 그림 드라이버와 충돌하니 건드리지 않고, 같은 그림 사본을 잠깐 내려서 보여 줌
    public sealed class BoxButtonFeedback : MonoBehaviour {
        public const float RejectSeconds = 0.15f;
        private const float IconPixels = 8f;
        private const float IconGapPixels = 2f;

        private static Sprite _icon;

        private SpriteRenderer _button;
        private SpriteRenderer _iconRenderer;
        private Coroutine _reject;

        private void Awake() {
            _button = GetComponent<SpriteRenderer>();
            if (_button == null)
                _button = GetComponentInChildren<SpriteRenderer>();
            BuildIcon();
        }

        private float Pixel => _button != null && _button.sprite != null ? 1f / _button.sprite.pixelsPerUnit : 1f / 40f;

        private void BuildIcon() {
            if (_button == null)
                return;

            var go = new GameObject("BoxIcon");
            go.transform.SetParent(transform, false);
            _iconRenderer = go.AddComponent<SpriteRenderer>();
            _iconRenderer.sprite = Icon();
            _iconRenderer.color = new Color(1f, 1f, 1f, 0.55f);
            _iconRenderer.sortingLayerID = _button.sortingLayerID;
            _iconRenderer.sortingOrder = _button.sortingOrder + 2;
            if (_button.sharedMaterial != null)
                _iconRenderer.sharedMaterial = _button.sharedMaterial;

            // 월드 크기 유지용 부모 스케일 상쇄. 위치 = 버튼 윗면 + 2px + 아이콘 반높이
            var scale = transform.lossyScale;
            go.transform.localScale = new Vector3(Mathf.Approximately(scale.x, 0f) ? 1f : 1f / scale.x, Mathf.Approximately(scale.y, 0f) ? 1f : 1f / scale.y, 1f);
            var top = _button.bounds.max.y + (IconGapPixels + IconPixels * 0.5f) * Pixel;
            go.transform.position = new Vector3(_button.bounds.center.x, top, transform.position.z);
        }

        public void SetPressed(bool pressed) {
            if (_iconRenderer != null)
                _iconRenderer.enabled = !pressed;
        }

        public void PlayReject() {
            if (_button == null || !isActiveAndEnabled)
                return;

            if (_reject != null)
                StopCoroutine(_reject);
            _reject = StartCoroutine(RejectRoutine());
        }

        private IEnumerator RejectRoutine() {
            var copyGo = new GameObject("RejectCopy");
            copyGo.transform.SetParent(_button.transform.parent, false);
            copyGo.transform.SetPositionAndRotation(_button.transform.position + Vector3.down * Pixel, _button.transform.rotation);
            copyGo.transform.localScale = _button.transform.localScale;
            var copy = copyGo.AddComponent<SpriteRenderer>();
            copy.sprite = _button.sprite;
            copy.color = _button.color;
            copy.flipX = _button.flipX;
            copy.flipY = _button.flipY;
            copy.drawMode = _button.drawMode;
            if (copy.drawMode != SpriteDrawMode.Simple)
                copy.size = _button.size;
            copy.sharedMaterial = _button.sharedMaterial;
            copy.sortingLayerID = _button.sortingLayerID;
            copy.sortingOrder = _button.sortingOrder;

            var wasEnabled = _button.enabled;
            _button.enabled = false;
            FixDbg.Log("box-button reject motion " + name);
            yield return new WaitForSeconds(RejectSeconds);

            _button.enabled = wasEnabled;
            Destroy(copyGo);
            _reject = null;
        }

        private void OnDisable() {
            if (_reject != null && _button != null)
                _button.enabled = true;
            _reject = null;
        }

        private static Sprite Icon() {
            if (_icon != null)
                return _icon;

            const int n = 8;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            var fill = new Color(0.86f, 0.68f, 0.42f, 1f);
            var edge = new Color(0.45f, 0.3f, 0.15f, 1f);
            var clear = new Color(0f, 0f, 0f, 0f);
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++) {
                    var border = x == 0 || y == 0 || x == n - 1 || y == n - 1;
                    var tape = (x == 3 || x == 4) && y > 0 && y < n - 1;
                    tex.SetPixel(x, y, border ? edge : tape ? edge : fill);
                }

            tex.Apply(false, true);
            _icon = Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 40f, 0, SpriteMeshType.FullRect);
            _icon.hideFlags = HideFlags.HideAndDontSave;
            return _icon;
        }
    }
}
