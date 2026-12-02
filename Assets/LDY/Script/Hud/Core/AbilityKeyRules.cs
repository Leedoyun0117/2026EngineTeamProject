namespace LDY.Hud.Core {
    // 능력별로 상태바에 보일 키. 태영 스킬 코드에서 확인한 사실만 둔다.
    // R(대상 고르기): UpdateState에서 rKey로 TargetSelector_HTY.TargetDetectAndSelect를 부르는 스킬
    //   CuttingSkill_HTY(Cut), StopObjSkill_HTY(Pause), OpacitySkill_HTY(Alpha), ReScaleObjSkill_HTY(Zoom).
    // R을 쓰지 않는 스킬: DragSkill_HTY(C 누르고 있기, 사거리 안 DragObj를 직접 찾음), CursorLighting_HTY(C),
    //   CopyPlayer_HTY(F, Tab), TpPlayer_HTY(Tab).
    public static class AbilityKeyRules {
        public static bool UsesSelectTarget(AbilitySlotState state) {
            if (!state.IsMapped)
                return false;

            switch (state.Id) {
                case AbilityId.Cut:
                case AbilityId.Pause:
                case AbilityId.Alpha:
                case AbilityId.Zoom:
                    return true;
                default:
                    return false;
            }
        }
    }
}
