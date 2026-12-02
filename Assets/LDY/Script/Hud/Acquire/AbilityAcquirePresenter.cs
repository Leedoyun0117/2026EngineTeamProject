using LDY.Hud.Core;
using UnityEngine;

namespace LDY.Hud {
    // 흡수 성공 이벤트 하나를 받아 AcquireSequence 순서대로 히트스톱 → 아이콘 비행 → 칸 강조 → 배너를 실행한다.
    // 각 단계의 그림은 뷰가, 순서와 길이는 AcquireSequence가 맡는다.
    public sealed class AbilityAcquirePresenter : MonoBehaviour, IHudPresenter, IHudTicker {
        [SerializeField] private HudSkin skin;
        [SerializeField] private HudKeyMap keyMap;
        [SerializeField] private AcquireFlightView flight;
        [SerializeField] private SlotFlashView slotFlash;
        [SerializeField] private AcquireBannerView banner;
        [SerializeField] private AcquireSfx sfx;

        private readonly HitStopHold _hitStop = new HitStopHold();
        private IAcquireSource _source;
        private IInputLockSource _player;
        private AcquireSequence _sequence;
        private AcquireEvent _event;
        private AcquireTimings _timings;
        private Camera _camera;

        public void Bind(HudPorts ports) {
            if (_source != null)
                _source.Acquired -= OnAcquired;

            Stop();
            _source = ports.Acquire;
            _player = ports.InputLock;
            if (_source != null)
                _source.Acquired += OnAcquired;
        }

        public void Tick(float deltaTime) {
            if (_sequence == null)
                return;

            var before = _sequence.Current;
            if (_sequence.Tick(deltaTime)) {
                Leave(before);
                Enter(_sequence.Current);
            }
            else {
                Render();
            }
        }

        private void OnDisable() => Stop();

        private void OnDestroy() {
            if (_source != null)
                _source.Acquired -= OnAcquired;
        }

        private void OnAcquired(AcquireEvent acquired) {
            Stop();
            _event = acquired;
            _timings = AbilityCueSettings.Shared.Timings;
            _sequence = new AcquireSequence(_timings, acquired.Kind);
            Enter(_sequence.Current);
        }

        private void Enter(AcquireStep step) {
            switch (step) {
                case AcquireStep.HitStop:
                    _hitStop.Begin();
                    Play(AcquireSound.Absorb);
                    break;
                case AcquireStep.Fly:
                    if (flight != null)
                        flight.Show(Icon());
                    Render();
                    break;
                case AcquireStep.SlotFlash:
                    Play(_event.Kind == AcquireKind.Duplicate ? AcquireSound.Duplicate : AcquireSound.Land);
                    Render();
                    break;
                case AcquireStep.Banner:
                    ShowBanner();
                    Play(AcquireSound.Banner);
                    break;
                default:
                    _sequence = null;
                    break;
            }
        }

        private void Leave(AcquireStep step) {
            switch (step) {
                case AcquireStep.HitStop:
                    _hitStop.End();
                    break;
                case AcquireStep.Fly:
                    if (flight != null)
                        flight.Hide();
                    break;
                case AcquireStep.SlotFlash:
                    if (slotFlash != null)
                        slotFlash.End();
                    break;
                case AcquireStep.Banner:
                    if (banner != null)
                        banner.Hide();
                    break;
            }
        }

        private void Render() {
            if (_sequence == null)
                return;

            switch (_sequence.Current) {
                case AcquireStep.Fly:
                    RenderFlight(_sequence.Progress);
                    break;
                case AcquireStep.SlotFlash:
                    if (slotFlash != null)
                        slotFlash.Show(_sequence.FrameInStep, _timings.FlashFrames, _timings.BounceFrames);
                    break;
            }
        }

        private void RenderFlight(float t) {
            var space = flight != null ? flight.Space : null;
            if (space == null || slotFlash == null || slotFlash.Icon == null)
                return;

            var to = ToPoint(space.InverseTransformPoint(slotFlash.Icon.position));
            var via = _player != null ? WorldToLocal(space, _player.PlayerBounds.CenterX, _player.PlayerBounds.CenterY) : to;
            var from = _event.HasOrigin ? WorldToLocal(space, _event.OriginX, _event.OriginY) : via;
            flight.Place(FlightPath.At(t, from, via, to), FlightPath.ScaleAt(t));
        }

        private HudPoint WorldToLocal(RectTransform space, float x, float y) {
            if (_camera == null || !_camera.isActiveAndEnabled)
                _camera = Camera.main;
            if (_camera == null)
                return default;

            var screen = _camera.WorldToScreenPoint(new Vector3(x, y, 0f));
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(space, screen, null, out var local)
                ? ToPoint(local)
                : default;
        }

        private static HudPoint ToPoint(Vector2 local) => new HudPoint(local.x, local.y);

        private void ShowBanner() {
            if (banner == null)
                return;

            var settings = AbilityCueSettings.Shared;
            var glyph = keyMap != null ? keyMap.Glyph(HudKey.UseSkill) : KeyGlyph.Unknown;
            banner.Show(Icon(), string.Format(settings.bannerFormat, Name()), string.Format(settings.hintFormat, glyph));
        }

        private Sprite Icon() {
            var entry = skin != null && _event.Slot.IsMapped ? skin.Find(_event.Slot.Id) : null;
            return entry != null && entry.icon != null ? entry.icon : skin != null ? skin.emptyIcon : null;
        }

        private string Name() {
            var entry = skin != null && _event.Slot.IsMapped ? skin.Find(_event.Slot.Id) : null;
            return entry != null && !string.IsNullOrEmpty(entry.displayName) ? entry.displayName : _event.Slot.SourceName;
        }

        private void Play(AcquireSound sound) {
            if (sfx != null)
                sfx.Play(sound);
        }

        private void Stop() {
            if (_sequence != null)
                Leave(_sequence.Current);
            _sequence = null;
            _hitStop.End();
            if (flight != null)
                flight.Hide();
            if (slotFlash != null)
                slotFlash.End();
            if (banner != null)
                banner.Hide();
        }
    }
}
