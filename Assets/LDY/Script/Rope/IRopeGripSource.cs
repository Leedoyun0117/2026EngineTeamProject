namespace LDY.Script {
    // 플레이어 스프라이트의 손/발 픽셀 정보(GripSample) 제공. 줄 코드가 스프라이트 구현을 몰라도 되게 분리
    public interface IRopeGripSource {
        bool TryGetSample(out GripSample sample);
    }

    // 줄이 계산한 매달림 회전각(라디안) → 플레이어 렌더러
    public interface IRopeAngleSink {
        void ReportRopeAngle(float radians);
    }

    public interface IRopeAngleSource {
        float RopeAngle { get; }
    }
}
