using UnityEngine;

namespace LDY.Script {
    public enum ScreenModeOption {
        FullScreen,
        Windowed
    }

    public interface IScreenModeSetting {
        ScreenModeOption Current { get; }
        void Apply(ScreenModeOption option);
    }

    // Screen.fullScreenMode에 바로 적용 + PlayerPrefs 저장. 사운드와 무관
    public class ScreenModeSetting : IScreenModeSetting {
        private const string Key = "Settings.ScreenMode";

        public ScreenModeOption Current =>
            Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen ||
            Screen.fullScreenMode == FullScreenMode.FullScreenWindow
                ? ScreenModeOption.FullScreen
                : ScreenModeOption.Windowed;

        public void Apply(ScreenModeOption option) {
            Set(option);
            PlayerPrefs.SetInt(Key, (int)option);
            PlayerPrefs.Save();
        }

        // 저장값 있으면 시작 시 1회 적용(재저장 안 함)
        public void ApplySaved() {
            if (PlayerPrefs.HasKey(Key))
                Set((ScreenModeOption)PlayerPrefs.GetInt(Key));
        }

        private static void Set(ScreenModeOption option) {
            Screen.fullScreenMode = option == ScreenModeOption.FullScreen
                ? FullScreenMode.FullScreenWindow
                : FullScreenMode.Windowed;
        }
    }
}