using System.Collections.Generic;
using JJB.Script.MovingBlock;
using JJB.Script.Player;
using LDY.Audio;
using LDY.Audio.Core;
using LDY.BoxButton.Core;
using UnityEngine;

namespace LDY.BoxButton {
    // 월드 1 상자로만 눌리는 버튼. 플레이어와 플레이어 복제체는 올라서도 반응하지 않는다.
    // 판정은 부딪힌 물체(또는 부모)의 상자 컴포넌트(PushableBlock) 유무로 한다. 규칙은 BoxPressRules(Core).
    // 눌리면 door에 담긴 그룹을 끈다. latch=true(기본)면 상자가 내려가도 꺼진 채로 둔다. latch=false면 상자가 모두 내려가면 다시 켠다.
    // 팀원 NormalButton·ButtonBox·ButtonParent는 건드리지 않는다.
    public sealed class BoxOnlyButton : MonoBehaviour {
        [SerializeField] private List<GameObject> door = new List<GameObject>();
        [SerializeField] private bool latch = true;

        private BoxPressState _state;

        public bool Latch => latch;
        public bool IsPressed => _state != null && _state.IsPressed;

        private void Awake() => _state = new BoxPressState(latch);

        // 이 콜라이더가 버튼을 누르는 상자인가(그림 드라이버도 같은 판정을 쓴다).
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
            if (_state == null || !Accepts(other, out var id)) return;
            if (!_state.Enter(id)) return;
            SfxPlayer.Play(SfxKey.ButtonPress);
            Apply();
        }

        private void OnTriggerExit2D(Collider2D other) {
            if (_state == null || !Accepts(other, out var id)) return;
            if (_state.Exit(id)) Apply();
        }

        private void Apply() {
            foreach (var target in door)
                if (target != null)
                    target.SetActive(!_state.IsPressed);
        }
    }
}
