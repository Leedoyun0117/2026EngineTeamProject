using System.Diagnostics;

namespace LDY.TrapSpawn {
    // 에디터·개발 빌드 전용(일반 빌드에선 호출·인자 계산째 제거)
    public static class TrapDbg {
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Log(string message) {
            UnityEngine.Debug.Log("[TrapDbg] " + message);
        }
    }
}
