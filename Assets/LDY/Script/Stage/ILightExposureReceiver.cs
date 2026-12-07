namespace LDY.Stage {
    // 빛 세기(0 = 어두움, 1 = 밝음) 수신
    // HTY RangeLighttingSkill_HTY에 반전 옵션이 생기면 그쪽(또는 LDY 어댑터)이 이 인터페이스로 밝기 전달
    // 현재 호출하는 곳 없음
    public interface ILightExposureReceiver {
        void OnLightExposure(float brightness01);
    }
}
