namespace LDY.Script {
    public enum VolumeChannel {
        Master,
        Bgm,
        Sfx
    }

    // 설정창 음량 읽기/쓰기 유일 창구. 0~1(선형), 실제 오디오 연결은 어댑터
    public interface IAudioVolume {
        float Get(VolumeChannel channel);
        void Set(VolumeChannel channel, float value);
    }
}