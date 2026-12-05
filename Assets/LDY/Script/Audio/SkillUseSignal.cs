using LDY.Audio.Core;

namespace LDY.Audio {
    // 능력 사용 성공 알림. 팀원 스킬 코드는 성공 지점에서 이 한 줄만 부른다(using 없이 전체 이름으로 써도 된다):
    //   LDY.Audio.SkillUseSignal.Raise(LDY.Audio.Core.SfxKey.AbilityZoom);
    // 실패·취소 경로에서는 부르지 않는다. 지금은 효과음만 내지만, 나중에 연출 등이 붙어도 호출부는 그대로다.
    // LDY.Audio는 autoReferenced라 Assembly-CSharp(팀원 스크립트)에서 바로 보인다.
    public static class SkillUseSignal {
        public static void Raise(SfxKey key) {
            SfxHookLog.Connected("SkillUseSignal", key + " 사용 성공");
            SfxPlayer.Play(key);
        }
    }
}
