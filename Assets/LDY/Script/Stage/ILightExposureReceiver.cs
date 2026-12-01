namespace LDY.Stage {
    // 빛 세기(0 = 어두움, 1 = 밝음)를 받는 쪽.
    // HTY RangeLighttingSkill_HTY에 반전 옵션이 생기면, 그쪽(또는 LDY 어댑터)이 계산한 밝기를 이 인터페이스로 넘겨 연결한다.
    // 지금은 아무도 호출하지 않는다.
    public interface ILightExposureReceiver {
        void OnLightExposure(float brightness01);
    }
}
