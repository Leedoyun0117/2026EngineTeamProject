using JJB.Script.Player;
using JJB.Script.Player.Interface;
using LDY.Audio;
using LDY.Audio.Core;
using LDY.Hud.Core;
using LDY.LockSwitch.Core;
using UnityEngine;

namespace LDY.LockSwitch {
    // 1-5 스위치. 연결된 회전 발판이 수평(0°/180°)으로 일정 시간 멈춰 있는 동안만 점등하고,
    // 점등 중에 F(JJB 상호작용)로 누르면 door(진한 초록 신호 블록 묶음)를 끈다. 한 번 누르면 래치되어 이후 발판이 다시 돌아도 열린 채로 둔다.
    // 발판은 Transform 각도로만 읽는다(RotateBlock의 private 상태·StopObj 호출에 기대지 않는다). 판정 규칙은 LockSwitchState(Core).
    // 상태 표시는 SpriteRenderer.color를 쓰지 않는다: 그림 3장이 있으면 body 그림을 바꾸고, 없으면 자식 램프(자기 소유 렌더러)의 색으로 임시 표시한다.
    public sealed class HorizontalLockSwitch : JJBInteractable, IInteractGate {
        [Header("연결")]
        [SerializeField] private Transform platform;
        [SerializeField] private GameObject door;

        [Header("판정")]
        [SerializeField, Min(0f)] private float toleranceDegrees = 3f;
        [SerializeField, Min(0f)] private float stillSeconds = 0.2f;
        [SerializeField, Min(0f)] private float motionEpsilonDegrees = 0.05f;

        [Header("표시(W1 스위치 그림이 생기면 세 장을 넣는다. 비면 램프 색으로 임시 표시)")]
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Sprite offSprite;
        [SerializeField] private Sprite litSprite;
        [SerializeField] private Sprite pressedSprite;
        [SerializeField] private Color lampOff = new Color(0.35f, 0.35f, 0.35f, 1f);
        [SerializeField] private Color lampLit = new Color(1f, 0.9f, 0.2f, 1f);
        [SerializeField] private Color lampPressed = new Color(0.25f, 0.9f, 0.35f, 1f);

        private LockSwitchState _state;
        private SpriteRenderer _lamp;

        public LockSwitchPhase Phase => _state != null ? _state.Phase : LockSwitchPhase.Off;

        // 안내(F 말풍선)는 점등 상태에서만 나온다.
        public bool PromptAvailable => _state != null && _state.IsLit;

        private void Awake() {
            _state = new LockSwitchState(toleranceDegrees, stillSeconds, motionEpsilonDegrees);
            if (body == null) body = GetComponent<SpriteRenderer>();
            BuildLamp();
            Refresh();
        }

        private void Update() {
            if (platform == null) return;
            if (_state.Tick(platform.eulerAngles.z, Time.deltaTime)) Refresh();
        }

        public override bool Interact(JJBPlayerInteract target) {
            if (!_state.TryPress()) return false;
            if (door != null) door.SetActive(false);
            SfxPlayer.Play(SfxKey.ButtonPress);
            Refresh();
            return true;
        }

        private bool _externalArt;

        // ObjectAnim이 body 그림을 태그로 재생한다. 램프 색 표시는 숨기고 더 쓰지 않는다.
        public void UseExternalArt() {
            _externalArt = true;
            if (_lamp != null) _lamp.gameObject.SetActive(false);
        }

        private bool HasArt => offSprite != null && litSprite != null && pressedSprite != null;

        private void BuildLamp() {
            if (HasArt || body == null || body.sprite == null) return;
            var go = new GameObject("Lamp");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.18f, 0f);
            go.transform.localScale = new Vector3(0.3f, 0.3f, 1f);
            _lamp = go.AddComponent<SpriteRenderer>();
            _lamp.sprite = body.sprite;
            _lamp.sortingLayerID = body.sortingLayerID;
            _lamp.sortingOrder = body.sortingOrder + 1;
        }

        private void Refresh() {
            var phase = Phase;
            if (_externalArt) return;
            if (HasArt && body != null) {
                body.sprite = phase == LockSwitchPhase.Pressed ? pressedSprite : phase == LockSwitchPhase.Lit ? litSprite : offSprite;
                return;
            }

            if (_lamp != null)
                _lamp.color = phase == LockSwitchPhase.Pressed ? lampPressed : phase == LockSwitchPhase.Lit ? lampLit : lampOff;
        }
    }
}
