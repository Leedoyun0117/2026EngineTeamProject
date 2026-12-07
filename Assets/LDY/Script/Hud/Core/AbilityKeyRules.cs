namespace LDY.Hud.Core {
    // 능력별 상태바 키. 태영 스킬 코드에서 직접 확인한 것만
    // R(대상 선택): UpdateState에서 rKey로 TargetSelector_HTY.TargetDetectAndSelect를 부르는 스킬
    //   CuttingSkill_HTY(Cut), StopObjSkill_HTY(Pause), OpacitySkill_HTY(Alpha), ReScaleObjSkill_HTY(Zoom).
    // R 안 쓰는 스킬: DragSkill_HTY(C 홀드, 사거리 안 DragObj 직접 탐색), CursorLighting_HTY(C),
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
