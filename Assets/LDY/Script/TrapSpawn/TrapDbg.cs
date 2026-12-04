using System.Diagnostics;

namespace LDY.TrapSpawn {
    // 에디터와 개발 빌드에서만 남는 디버그 로그(일반 빌드에서는 호출과 인자 계산이 사라진다).
    public static class TrapDbg {
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Log(string message) {
            UnityEngine.Debug.Log("[TrapDbg] " + message);
        }
    }
}
