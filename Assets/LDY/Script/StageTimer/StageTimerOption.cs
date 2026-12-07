using UnityEngine;

namespace LDY.Script {
    // 설정 창 "타이머 켜기/끄기". 기본 켜짐. 저장 키는 다른 설정과 같은 Settings.* 묶음
    // 꺼도 시간은 셈, 표시만 다름
    public static class StageTimerOption {
        public const string PrefKey = "Settings.ShowStageTimer";

        private static int _cached = -1;

        public static bool Visible {
            get {
                if (_cached < 0) _cached = PlayerPrefs.GetInt(PrefKey, 1) == 0 ? 0 : 1;
                return _cached == 1;
            }
            set {
                _cached = value ? 1 : 0;
                PlayerPrefs.SetInt(PrefKey, _cached);
                PlayerPrefs.Save();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() => _cached = -1;
    }
}
