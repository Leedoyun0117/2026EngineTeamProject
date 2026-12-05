using LDY.Hud.Core;
using UnityEngine;

namespace LDY.Hud {
    // 멈춘 대상 하나에 붙는 표시 묶음: 회색 틴트, 흰색 번쩍임, 둘레 테두리 장식(또는 진행 표시), 퍼지는 픽셀 링.
    // 전부 대상 스프라이트의 자식이라 회전·이동을 따라가고, 대상이 파괴되면 같이 사라진다. 쓰고 나면 풀로 돌아간다.
    // 테두리 장식은 대상 스프라이트 로컬 경계를 따르되 스케일은 상쇄해(비균일 스케일 포함) 칸이 항상 정사각형 1/ppu로 보인다.
    internal sealed class StopCueView : MonoBehaviour {
        private const int MaxCells = 512;

        private enum Phase {
            Idle,
            Holding,
            Releasing
        }

        private readonly PixelRingPainter _ringPaint = new PixelRingPainter();
        private readonly PixelRingPainter _burstPaint = new PixelRingPainter();
        private SpriteRenderer _tint;
        private SpriteRenderer _flash;
        private SpriteRenderer _ring;
        private SpriteRenderer _burst;
        private SpriteRenderer _source;
        private Phase _phase;
        private float _startTime;
        private float _releaseTime;
        private PixelCell[] _perimeter = new PixelCell[0];
        private int _perimeterW;
        private int _perimeterH;
        private long _ringKey = -1;
        private int _burstRadiusShown = -1;

        // 진행 표시가 들어올 자리. HasProgress면 점선 장식 대신 반시계로 채워지는 테두리를 그린다(HTY 시간 공개 뒤 연결).
        public StopProgress Progress { get; set; }

        public bool Holding => _phase == Phase.Holding;

        public static StopCueView Create(Transform parent) {
            var go = new GameObject("LDY_StopCue") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<StopCueView>();
            view._tint = view.Child("Tint");
            view._flash = view.Child("Flash");
            view._ring = view.Child("Ring");
            view._burst = view.Child("Burst");
            go.SetActive(false);
            return view;
        }

        public void Begin(SpriteRenderer source, AbilityCueSettings settings, float now) {
            _source = source;
            _phase = Phase.Holding;
            _startTime = now;
            _ringKey = -1;
            _burstRadiusShown = -1;
            Progress = StopProgress.None;
            transform.SetParent(source.transform, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;
            gameObject.SetActive(true);
            foreach (var renderer in new[] { _flash, _ring, _burst }) {
                renderer.sharedMaterial = settings.outlineMaterial;
                renderer.enabled = false;
            }

            // 틴트는 단색 실루엣 머티리얼이 아니라 그림을 살리는 전용 머티리얼. 못 구하면 틴트 없이 나머지 연출만 낸다.
            _tint.sharedMaterial = TintMaterial(settings);
            _tint.enabled = false;
        }

        private static Material _fallbackTint;

        private static Material TintMaterial(AbilityCueSettings settings) {
            if (settings.stopTintMaterial != null)
                return settings.stopTintMaterial;
            if (_fallbackTint != null)
                return _fallbackTint;

            var shader = Shader.Find("LDY/SpriteStopTint");
            if (shader == null) {
                HudWarnings.Once("stop-tint", "멈춤 틴트 셰이더(LDY/SpriteStopTint)를 못 찾음. 틴트 없이 표시(LDY/HUD/5. Build Ability Cue Settings)");
                return null;
            }

            _fallbackTint = new Material(shader) { name = "LDY_StopTint(runtime)", hideFlags = HideFlags.DontSave };
            return _fallbackTint;
        }

        public void Release(float now) {
            if (_phase != Phase.Holding)
                return;

            _phase = Phase.Releasing;
            _releaseTime = now;
        }

        // 풀로 돌려보낼 때. 대상이 이미 파괴됐으면 부르지 않는다(자식이라 같이 파괴됨).
        public void Recycle(Transform pool) {
            _phase = Phase.Idle;
            _source = null;
            foreach (var renderer in new[] { _tint, _flash, _ring, _burst })
                if (renderer != null)
                    renderer.enabled = false;
            if (pool != null)
                transform.SetParent(pool, false);
            gameObject.SetActive(false);
        }

        // false를 돌려주면 끝난 것(풀로 돌려보낸다).
        public bool Tick(float now, AbilityCueSettings settings) {
            if (_source == null)
                return false;

            var visible = _source.enabled && _source.gameObject.activeInHierarchy && _source.sprite != null;
            // 틴트·번쩍임은 원본 모습을 복제하므로 알파 0인 투명 부모에선 그리지 않는다(큰 단색 판이 됨). 테두리 링은 경계만 쓰므로 그대로.
            var drawn = SpriteOutline.IsDrawn(_source);
            var intensity = settings.stopCueIntensity;
            var flashSeconds = StopCueMotion.FlashSeconds(settings.stopFlashSeconds);

            if (_phase == Phase.Releasing) {
                var elapsed = now - _releaseTime;
                _tint.enabled = false;
                _ring.enabled = false;
                _burst.enabled = false;
                var on = drawn && intensity > 0f && StopCueMotion.Flash(elapsed, flashSeconds) > 0f;
                Mirror(_flash, on, new Color(1f, 1f, 1f, intensity), 2);
                return elapsed < flashSeconds;
            }

            var held = now - _startTime;
            var tint = settings.stopTintColor;
            Mirror(_tint, drawn && _tint.sharedMaterial != null, new Color(tint.r, tint.g, tint.b, StopTintRules.Alpha(tint.a)), 1);
            var flashOn = drawn && intensity > 0f && StopCueMotion.Flash(held, flashSeconds) > 0f;
            Mirror(_flash, flashOn, new Color(1f, 1f, 1f, intensity), 2);

            if (!visible || !Layout(out var cellsW, out var cellsH, out var ppu)) {
                _ring.enabled = false;
                _burst.enabled = false;
                return true;
            }

            DrawRing(settings, cellsW, cellsH, ppu, now);
            DrawBurst(settings, cellsW, cellsH, ppu, held);
            return true;
        }

        // 테두리 장식·링의 기준(대상 스프라이트 로컬 경계 칸 수). 파편이 시작할 월드 위치 계산에도 쓴다.
        public bool TryBox(out int cellsW, out int cellsH, out float ppu) {
            cellsW = cellsH = 0;
            ppu = 1f;
            return _source != null && _source.sprite != null && Layout(out cellsW, out cellsH, out ppu);
        }

        // 경계 위 칸 (x,y)의 월드 위치(칸 중심). 대상이 회전해 있어도 맞는다.
        public Vector3 CellWorld(int x, int y, int cellsW, int cellsH, float ppu) {
            var local = new Vector3((x - (cellsW - 1) * 0.5f) / ppu, (y - (cellsH - 1) * 0.5f) / ppu, 0f);
            return _ring.transform.TransformPoint(local);
        }

        public SpriteRenderer Source => _source;

        public float CellSize(float ppu) => 1f / ppu;

        private bool Layout(out int cellsW, out int cellsH, out float ppu) {
            var sprite = _source.sprite;
            ppu = sprite != null ? sprite.pixelsPerUnit : 1f;
            cellsW = cellsH = 0;
            if (sprite == null)
                return false;

            var scale = _source.transform.lossyScale;
            var sx = Mathf.Max(Mathf.Abs(scale.x), 1e-4f);
            var sy = Mathf.Max(Mathf.Abs(scale.y), 1e-4f);
            var bounds = _source.localBounds;
            cellsW = Mathf.Max(2, Mathf.RoundToInt(bounds.size.x * sx * ppu));
            cellsH = Mathf.Max(2, Mathf.RoundToInt(bounds.size.y * sy * ppu));

            // 스케일을 상쇄해 월드에서 1칸 = 1/ppu. 중심은 로컬 경계 중심.
            var inverse = new Vector3(Safe(1f / (scale.x == 0f ? 1e-4f : scale.x)), Safe(1f / (scale.y == 0f ? 1e-4f : scale.y)), 1f);
            foreach (var renderer in new[] { _ring, _burst }) {
                renderer.transform.localPosition = bounds.center;
                renderer.transform.localRotation = Quaternion.identity;
                renderer.transform.localScale = inverse;
            }

            return cellsW + 2 * 4 <= MaxCells && cellsH + 2 * 4 <= MaxCells;
        }

        private static float Safe(float value) => float.IsInfinity(value) || float.IsNaN(value) ? 1f : value;

        private void DrawRing(AbilityCueSettings settings, int cellsW, int cellsH, float ppu, float now) {
            var margin = settings.stopRingMargin;
            var width = cellsW + 2 * margin;
            var height = cellsH + 2 * margin;
            if (width > MaxCells || height > MaxCells) {
                _ring.enabled = false;
                return;
            }

            if (width != _perimeterW || height != _perimeterH) {
                _perimeter = StopRingRules.Perimeter(width, height);
                _perimeterW = width;
                _perimeterH = height;
            }

            var recreated = _ringPaint.Ensure(width, height, ppu);
            var filled = Progress.HasProgress ? StopRingRules.FilledCells(Progress.Fraction, _perimeter.Length) : -1;
            var step = filled >= 0 ? filled : StopRingRules.MarqueeStep(now, settings.marqueeStepSeconds);
            var key = ((long)step * 1000L + settings.marqueeSpacing) * 100L + settings.marqueeDash + (filled >= 0 ? 1L << 40 : 0L);
            if (recreated || key != _ringKey) {
                _ringKey = key;
                for (var i = 0; i < _perimeter.Length; i++) {
                    var lit = filled >= 0 ? i < filled : StopRingRules.MarqueeLit(i, step, settings.marqueeSpacing, settings.marqueeDash);
                    _ringPaint.Set(_perimeter[i].X, _perimeter[i].Y, lit);
                }

                _ringPaint.Apply();
            }

            _ring.sprite = _ringPaint.Sprite;
            _ring.color = settings.stopRingColor;
            Order(_ring, 3);
            _ring.enabled = true;
        }

        private void DrawBurst(AbilityCueSettings settings, int cellsW, int cellsH, float ppu, float held) {
            var seconds = settings.stopRingBurstSeconds;
            var intensity = settings.stopCueIntensity;
            var fade = StopCueMotion.Fade(held, seconds);
            if (intensity <= 0f || fade <= 0f) {
                _burst.enabled = false;
                return;
            }

            var margin = settings.stopRingMargin;
            var maxMargin = margin + settings.stopRingBurstRadius;
            var radius = StopCueMotion.RingRadius(held, seconds, settings.stopRingBurstRadius);
            var recreated = _burstPaint.Ensure(cellsW + 2 * maxMargin, cellsH + 2 * maxMargin, ppu);
            if (recreated || radius != _burstRadiusShown) {
                _burstRadiusShown = radius;
                _burstPaint.ClearAll();
                var current = margin + radius - 1;
                var ring = StopRingRules.Perimeter(cellsW + 2 * current, cellsH + 2 * current);
                var shift = maxMargin - current;
                foreach (var cell in ring)
                    _burstPaint.Set(cell.X + shift, cell.Y + shift, true);
                _burstPaint.Apply();
            }

            _burst.sprite = _burstPaint.Sprite;
            _burst.color = new Color(1f, 1f, 1f, fade * intensity);
            Order(_burst, 4);
            _burst.enabled = true;
        }

        private void Mirror(SpriteRenderer copy, bool on, Color color, int orderOffset) {
            copy.enabled = on;
            if (!on)
                return;

            copy.sprite = _source.sprite;
            copy.flipX = _source.flipX;
            copy.flipY = _source.flipY;
            copy.drawMode = _source.drawMode;
            if (_source.drawMode != SpriteDrawMode.Simple)
                copy.size = _source.size;
            copy.color = color;
            Order(copy, orderOffset);
        }

        private void Order(SpriteRenderer renderer, int offset) {
            renderer.sortingLayerID = _source.sortingLayerID;
            renderer.sortingOrder = _source.sortingOrder + offset;
        }

        private SpriteRenderer Child(string name) {
            var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(transform, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.enabled = false;
            return renderer;
        }

        private void OnDestroy() {
            _ringPaint.Dispose();
            _burstPaint.Dispose();
        }
    }
}
