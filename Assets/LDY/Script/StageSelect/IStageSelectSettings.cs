namespace LDY.StageSelect {
    public enum VolumeKind {
        Master,
        Bgm,
        Sfx
    }

    // 실제 저장(PlayerPrefs, 믹서)은 어댑터가 타이틀과 같은 구현에 연결
    public interface IStageSelectSettings {
        float GetVolume(VolumeKind kind);
        void SetVolume(VolumeKind kind, float value);
        bool IsFullScreen { get; }
        void SetFullScreen(bool fullScreen);

        // 꺼도 시간은 셈(기록용)
        bool ShowStageTimer { get; }
        void SetShowStageTimer(bool shown);
    }
}
