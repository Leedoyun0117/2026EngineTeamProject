using System;
using JJB.Script.Player;
using UnityEngine;

namespace LDY.Script {
    // 사망 연출 동안 이동·Alt 입력 잠금 1회. 잠금/게이트 없는 플레이어엔 LDY 어댑터 부착
    internal sealed class DeathInputBlock : IDisposable {
        private IDisposable _token;

        public bool Engage(GameObject player) {
            if (_token != null)
                return false;

            if (!player.TryGetComponent<PlayerInputLock>(out var inputLock))
                inputLock = player.AddComponent<PlayerInputLock>();

            _token = inputLock.Lock.Acquire();
            BlockJump(player);
            return true;
        }

        public void Dispose() {
            _token?.Dispose();
            _token = null;
        }

        // 게이트는 JJBPlayer가 있어야 붙음. 타이틀 플레이어 등에 JJB 컴포넌트 끌어오기 방지
        private static void BlockJump(GameObject player) {
            if (!player.TryGetComponent<JJBControlGate>(out var gate)) {
                if (!player.TryGetComponent<JJBPlayer>(out _))
                    return;

                gate = player.AddComponent<JJBControlGate>();
            }

            gate.SetJumpBlocked(true);
        }
    }
}
