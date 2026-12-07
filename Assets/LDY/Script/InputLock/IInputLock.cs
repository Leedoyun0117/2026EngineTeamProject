using System;

namespace LDY.Script {
    public interface IInputLock {
        bool IsLocked { get; }
        event Action<bool> LockChanged;

        // 토큰 Dispose로 해제. 활성 토큰이 하나라도 있으면 잠김
        IDisposable Acquire();
    }
}