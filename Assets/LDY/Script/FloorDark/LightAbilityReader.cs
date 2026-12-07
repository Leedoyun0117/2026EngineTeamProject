using HTY._01.Scripts.Skill;
using LDY.Hud.Adapters;
using LDY.Hud.Core;

namespace LDY.FloorDark {
    // 밝기(Luminosity) 능력 보유 여부 읽기 전용. SkillManager_HTY.CurrentSkill을 매 프레임 확인
    // 이벤트 구독 대신 폴링하는 이유: 씬 재시작으로 SkillManager가 바뀌어도 재구독 불필요 + 한 프레임도 안 어긋남
    // 스킬 이름 → 능력 변환은 HUD와 같은 HtySkillAbilitySource.SlotOf 사용, 스킬 바뀔 때만 재계산
    internal sealed class LightAbilityReader {
        private SkillManager_HTY _manager;
        private SkillSo_HTY _skill;
        private bool _holds;

        public bool HoldsLight() {
            var manager = SkillManager_HTY.Instance;
            if (manager == null) {
                _manager = null;
                _skill = null;
                _holds = false;
                return false;
            }

            var skill = manager.CurrentSkill;
            if (manager != _manager || skill != _skill) {
                _manager = manager;
                _skill = skill;
                _holds = HtySkillAbilitySource.SlotOf(manager, skill).Id == AbilityId.Light;
            }

            return _holds;
        }
    }
}
