using UnityEngine;

namespace LDY.Script {
    // 외부(컷씬 등)에선 Lock.Acquire()로 잠그고 토큰 Dispose로 해제
    public class PlayerInputLock : MonoBehaviour {
        private InputLockService _service;

        public IInputLock Lock => _service ??= new InputLockService();
    }
}