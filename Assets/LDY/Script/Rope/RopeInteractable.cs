using JJB.Script.Player;
using JJB.Script.Player.Interface;
using UnityEngine;

namespace LDY.Script {
    // JJB 상호작용(F) 진입점. TryGrab만 호출하는 얇은 어댑터라 줄 로직에 JJB 타입이 안 섞임
    [RequireComponent(typeof(RopeHangController))]
    public class RopeInteractable : JJBInteractable {
        private IRopeGrabber _grabber;

        private void Awake() {
            _grabber = GetComponent<IRopeGrabber>();
        }

        // 실제로 잡았는지 반환
        public override bool Interact(JJBPlayerInteract target) {
            return _grabber != null && _grabber.TryGrab();
        }
    }
}
