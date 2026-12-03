using HTY._01.Scripts.Skill;
using LDY.Hud.Adapters;
using LDY.Hud.Core;

namespace LDY.FloorDark {
    // 플레이어가 밝기(Luminosity) 능력을 들고 있는지 읽기만 한다. 태영 SkillManager_HTY.CurrentSkill을 매 프레임 본다.
    // 이벤트 구독 대신 직접 읽는 이유: 씬 재시작으로 SkillManager가 바뀌어도 구독을 다시 걸 필요가 없고 한 프레임도 어긋나지 않는다.
    // 스킬 이름 -> 능력 변환은 HUD가 쓰는 HtySkillAbilitySource.SlotOf를 그대로 쓰고, 스킬이 바뀔 때만 다시 계산한다.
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
