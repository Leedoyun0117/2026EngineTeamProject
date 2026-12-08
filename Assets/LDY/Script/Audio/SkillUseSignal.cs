using LDY.Audio.Core;

namespace LDY.Audio {
    // 능력 사용 성공 알림. 팀원 스킬 코드는 성공 지점에서 이 한 줄만 호출(using 없이 풀네임도 가능):
    //   LDY.Audio.SkillUseSignal.Raise(LDY.Audio.Core.SfxKey.AbilityZoom);
    // 실패·취소 경로에선 호출 금지. 지금은 SFX만이지만 나중에 연출이 붙어도 호출부는 그대로
    // LDY.Audio가 autoReferenced라 Assembly-CSharp(팀원 스크립트)에서 바로 보임
    public static class SkillUseSignal {
        public static void Raise(SfxKey key) {
            SfxHookLog.Connected("SkillUseSignal", key + " 사용 성공");
            SfxPlayer.Play(key);
        }
    }
}
