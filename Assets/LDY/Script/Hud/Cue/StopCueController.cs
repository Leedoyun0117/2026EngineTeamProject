using System.Collections.Generic;
using LDY.Audio;
using LDY.Audio.Core;
using LDY.Hud.Core;
using UnityEngine;

namespace LDY.Hud {
    // StopObjSkill_HTY 표시 총괄. _stopObj 변화를 StopCueTracker로 멈춤/풀림 이벤트로 변환,
    // 대상별 StopCueView(풀링)와 파편 풀 관리. Tick은 AbilityCuePresenter가 매 프레임 호출(씬·프리팹 수정 없음)
    internal sealed class StopCueController {
        private readonly StopCueStateReader _reader = new StopCueStateReader();
        private readonly StopCueTracker _tracker = new StopCueTracker();
        private readonly List<StopCueEvent> _events = new List<StopCueEvent>();
        private readonly Dictionary<int, GameObject> _targets = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, StopCueView> _holding = new Dictionary<int, StopCueView>();
        private readonly Dictionary<int, StopIndicatorView> _indicators = new Dictionary<int, StopIndicatorView>();
        private readonly List<StopCueView> _active = new List<StopCueView>();
        private readonly List<int> _dead = new List<int>();
        private readonly List<Vector3> _origins = new List<Vector3>();
        private readonly Stack<StopCueView> _pool = new Stack<StopCueView>();
        private readonly StopDebrisPool _debris = new StopDebrisPool();
        private readonly HitStopHold _hitStop = new HitStopHold();
        private Transform _root;
        private float _hitStopEnd;
        private bool _warned;

        public void Tick(AbilityCueSettings settings) {
            if (!settings.stopCueEnabled || settings.outlineMaterial == null || !_reader.Available) {
                if (settings.stopCueEnabled && !_warned) {
                    _warned = true;
                    HudWarnings.Once("stop-cue", "멈춤 표시를 못 켬(외곽선 머티리얼 또는 StopObjSkill_HTY._stopObj/_isStop 없음)");
                }

                Reset();
                return;
            }

            var now = Time.unscaledTime;
            var current = _reader.Current();
            var id = current != null ? current.GetInstanceID() : 0;
            if (current != null)
                _targets[id] = current;

            Sweep(now);
            _events.Clear();
            _tracker.Update(id, _events);
            foreach (var entry in _events)
                Handle(entry, settings, now);

            for (var i = _active.Count - 1; i >= 0; i--) {
                var view = _active[i];
                if (view == null) {
                    _active.RemoveAt(i);
                    continue;
                }

                if (!view.Tick(now, settings)) {
                    _active.RemoveAt(i);
                    Recycle(view);
                }
            }

            TickIndicators(now);
            _debris.Tick(now);
            if (_hitStop.Active && now >= _hitStopEnd)
                _hitStop.End();
        }

        // _stopObj 기준. 이 대상을 R로 골라 C 누르면 해제
        public bool IsStopped(GameObject target) => target != null && _tracker.IsActive(target.GetInstanceID());

        public void Reset() {
            _hitStop.End();
            _tracker.Clear();
            _events.Clear();
            _targets.Clear();
            _holding.Clear();
            for (var i = _active.Count - 1; i >= 0; i--)
                if (_active[i] != null)
                    Recycle(_active[i]);
            _active.Clear();
            _debris.HideAll();
            foreach (var indicator in _indicators.Values)
                if (indicator != null)
                    Object.Destroy(indicator.gameObject);
            _indicators.Clear();
        }

        // 끝났거나(풀림 후 페이드 완료) 대상이 파괴됐으면 제거
        private void TickIndicators(float now) {
            if (_indicators.Count == 0)
                return;

            _dead.Clear();
            foreach (var pair in _indicators)
                if (pair.Value == null || !pair.Value.Tick(now))
                    _dead.Add(pair.Key);
            foreach (var id in _dead)
                RemoveIndicator(id);
        }

        private void RemoveIndicator(int id) {
            if (!_indicators.TryGetValue(id, out var indicator))
                return;

            _indicators.Remove(id);
            if (indicator != null)
                Object.Destroy(indicator.gameObject);
        }

        public void Dispose() {
            Reset();
            _debris.Dispose();
            if (_root != null)
                Object.Destroy(_root.gameObject);
            _pool.Clear();
        }

        // 파괴된 대상은 풀림 연출 없이 정리. 표시는 자식이라 이미 같이 파괴됨
        private void Sweep(float now) {
            _dead.Clear();
            foreach (var pair in _targets)
                if (pair.Value == null)
                    _dead.Add(pair.Key);

            foreach (var id in _dead) {
                _targets.Remove(id);
                _holding.Remove(id);
                _events.Clear();
                _tracker.Drop(id, _events);
            }
        }

        private void Handle(StopCueEvent entry, AbilityCueSettings settings, float now) {
            switch (entry.Kind) {
                case StopCueEventKind.Stopped:
                    OnStopped(entry.Id, settings, now);
                    break;
                case StopCueEventKind.Released:
                    OnReleased(entry.Id, settings, now);
                    break;
                default:
                    _holding.Remove(entry.Id);
                    break;
            }
        }

        private void OnStopped(int id, AbilityCueSettings settings, float now) {
            if (!_targets.TryGetValue(id, out var target) || target == null)
                return;

            // 꺾쇠는 틴트·링과 별개라 스프라이트를 못 찾아도 부착
            RemoveIndicator(id);
            var indicator = StopIndicatorView.Create(target, settings.outlineMaterial, Root());
            if (indicator != null)
                _indicators[id] = indicator;

            var sprite = FindSprite(target);
            if (sprite == null)
                return;

            var view = Acquire();
            view.Begin(sprite, settings, now);
            _holding[id] = view;
            _active.Add(view);

            var hitStop = StopCueMotion.HitStopSeconds(settings.stopHitStopSeconds);
            if (hitStop > 0f && settings.stopCueIntensity > 0f && !_hitStop.Active) {
                _hitStop.Begin();
                _hitStopEnd = now + hitStop;
            }

            PlaySound(SfxKey.AbilityPause);
        }

        private void OnReleased(int id, AbilityCueSettings settings, float now) {
            // 영구 멈춤(PermanentStopLatch) 대상은 스킬 해제 후에도 멈춰 있으니 꺾쇠 유지. 링은 평소대로 종료
            _targets.TryGetValue(id, out var released);
            var latched = LDY.StageFix.PermanentStopLatch.IsLatched(released);
            if (!latched && _indicators.TryGetValue(id, out var indicator) && indicator != null)
                indicator.Release(now);
            _targets.Remove(id);
            if (!_holding.TryGetValue(id, out var view))
                return;

            _holding.Remove(id);
            if (view == null)
                return;

            // 영구 멈춤 벽은 계속 멈춰 있으니 풀림 파편·소리 생략(링·틴트만 끔)
            if (!latched)
                SpawnDebris(view, settings, now);
            view.Release(now);
            if (!latched)
                PlaySound(SfxKey.AbilityPauseRelease);
        }

        private void SpawnDebris(StopCueView view, AbilityCueSettings settings, float now) {
            var count = StopCueMotion.Scaled(settings.releaseDebrisCount, settings.stopCueIntensity);
            if (count <= 0 || view.Source == null || !view.TryBox(out var cellsW, out var cellsH, out var ppu))
                return;

            var perimeter = StopRingRules.Perimeter(cellsW, cellsH);
            _origins.Clear();
            for (var i = 0; i < count; i++) {
                var cell = perimeter[i * perimeter.Length / count];
                _origins.Add(view.CellWorld(cell.X, cell.Y, cellsW, cellsH, ppu));
            }

            var source = view.Source;
            _debris.Spawn(Root(), settings.outlineMaterial, source.sortingLayerID, source.sortingOrder + 5,
                settings.stopRingColor, view.CellSize(ppu), _origins, now, settings.releaseDebrisSeconds, settings.releaseDebrisSpeed);
        }

        private StopCueView Acquire() {
            while (_pool.Count > 0) {
                var view = _pool.Pop();
                if (view != null)
                    return view;
            }

            return StopCueView.Create(Root());
        }

        private void Recycle(StopCueView view) {
            view.Recycle(Root());
            _pool.Push(view);
        }

        private Transform Root() {
            if (_root == null) {
                var go = new GameObject("LDY_StopCuePool") { hideFlags = HideFlags.DontSave };
                _root = go.transform;
                _pool.Clear();
            }

            return _root;
        }

        // TargetSelector_HTY 기준(대상 자신의 SpriteRenderer). 없으면 표시용이 아닌 자식
        private static SpriteRenderer FindSprite(GameObject target) {
            if (target.TryGetComponent<SpriteRenderer>(out var own))
                return own;

            foreach (var child in target.GetComponentsInChildren<SpriteRenderer>(true))
                if ((child.hideFlags & HideFlags.DontSave) == 0)
                    return child;
            return null;
        }

        // 멈춤/풀림 소리는 SoundBank(AbilityPause/AbilityPauseRelease) 사용. AbilityCueSettings의 stopClip/releaseClip은 미사용
        private static void PlaySound(SfxKey key) => SfxPlayer.Play(key);
    }
}
