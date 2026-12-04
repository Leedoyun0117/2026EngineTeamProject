using System.Diagnostics;

namespace LDY.Spider {
    // 에디터와 개발 빌드에서만 남는 디버그 로그. 일반 빌드에서는 호출 자체가 사라져 인자 계산도 하지 않는다.
    public static class SpiderDbg {
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Log(string message) {
            UnityEngine.Debug.Log("[SpiderDbg] " + message);
        }
    }
}
