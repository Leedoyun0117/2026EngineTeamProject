using System.Collections.Generic;
using JJB.Script.MovingBlock;
using JJB.Script.Player;
using LDY.Audio;
using LDY.Audio.Core;
using LDY.BoxButton.Core;
using UnityEngine;

namespace LDY.BoxButton {
    // 월드 1 상자로만 눌림. 플레이어·복제체는 올라서도 무반응
    // 판정은 부딪힌 물체(또는 부모)의 PushableBlock 유무. 규칙은 BoxPressRules
    // 눌리면 door 그룹을 끔. latch=true(기본)면 상자가 내려가도 유지, false면 상자가 다 내려가면 다시 켬
    // 팀원 NormalButton·ButtonBox·ButtonParent는 건드리지 않음
    public sealed class BoxOnlyButton : MonoBehaviour {
        [SerializeField] private List<GameObject> door = new List<GameObject>();
        [SerializeField] private bool latch = true;

        private BoxPressState _state;
        private readonly RejectGate _reject = new RejectGate();
        private BoxButtonFeedback _feedback;

        public bool Latch => latch;
        public bool IsPressed => _state != null && _state.IsPressed;

        private void Awake() {
            _state = new BoxPressState(latch);
            _feedback = GetComponent<BoxButtonFeedback>();
            if (_feedback == null)
                _feedback = gameObject.AddComponent<BoxButtonFeedback>();
        }

        // 그림 드라이버도 같은 판정 사용
        public static bool Accepts(Collider2D other, out int boxId) {
            boxId = 0;
            if (other == null) return false;
            var box = other.GetComponentInParent<PushableBlock>();
            var hasPlayer = other.GetComponentInParent<JJBPlayerMovement>() != null;
            if (!BoxPressRules.IsPresser(box != null, hasPlayer, other.tag)) return false;
            boxId = box.gameObject.GetInstanceID();
            return true;
        }

        private void OnTriggerEnter2D(Collider2D other) {
            if (_state == null) return;
            if (!Accepts(other, out var id)) {
                TryReject(other);
                return;
            }

            if (!_state.Enter(id)) return;
            SfxPlayer.Play(SfxKey.ButtonPress);
            Apply();
        }

        // 계속 서 있어도 거절 반응은 1초에 한 번까지
        private void OnTriggerStay2D(Collider2D other) {
            if (_state != null && !Accepts(other, out _))
                TryReject(other);
        }

        private void TryReject(Collider2D other) {
            var player = other.GetComponentInParent<JJBPlayerMovement>();
            var hasBox = other.GetComponentInParent<PushableBlock>() != null;
            if (!BoxPressRules.IsRejected(hasBox, player != null, other.tag)) return;

            var who = player != null ? player.gameObject.GetInstanceID() : other.gameObject.GetInstanceID();
            if (!_reject.TryReact(who, Time.unscaledTime)) return;

            SfxPlayer.Play(SfxKey.MenuClick, 0.3f);
            _feedback.PlayReject();
            LDY.StageFix.FixDbg.Log("box-button rejected " + other.name + " (only boxes press this)");
        }

        private void OnTriggerExit2D(Collider2D other) {
            if (_state == null || !Accepts(other, out var id)) return;
            if (_state.Exit(id)) Apply();
        }

        private void Apply() {
            foreach (var target in door)
                if (target != null)
                    target.SetActive(!_state.IsPressed);
            if (_feedback != null)
                _feedback.SetPressed(_state.IsPressed);
        }
    }
}
