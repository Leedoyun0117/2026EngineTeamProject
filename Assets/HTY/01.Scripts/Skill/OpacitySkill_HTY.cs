using HTY._01.Scripts.Skill;
using UnityEngine;
using UnityEngine.InputSystem;

public class OpacitySkill_HTY : MonoBehaviour, ISkill_HTY
{
    private TargetSelector_HTY _targetSelector;

    public SkillSo_HTY _skillSO { get; set; }
    public SkillState _skillState { get; set; }

    public bool CanUse() => true;

    public void Init()
    {
        _targetSelector = GetComponentInParent<TargetSelector_HTY>();
        _skillState = SkillState.Opacity;
        _skillSO = SkillManager_HTY.Instance._stateToSoDict[_skillState];
    }

    public void UseSkill()
    {
        if (!CanUse() || _targetSelector == null || _targetSelector._currentTarget == null)
        {
            LDY.StageFix.FixDbg.Log("opacity use ignored: no aimed target (R로 먼저 조준)");
            return;
        }

        // 투명 상태에서도 다시 조준해 쓸 수 있다(점선 테두리로 위치를 알 수 있다). 맞닿은 칸 전체가 같이 바뀐다.
        if (_targetSelector._currentTarget.TryGetComponent(out OpacityObj_HTY block))
            block.ChangeOpacity();

        _targetSelector.ExitTarget();
    }

    public void Enter()
    {
    }

    public void UpdateState()
    {
        if (Keyboard.current.cKey.wasPressedThisFrame)
            UseSkill();
        if (Keyboard.current.rKey.wasPressedThisFrame)
            _targetSelector.TargetDetectAndSelect(CanIf.CanOpacity);
    }

    public void Exit()
    {
        _targetSelector.ExitTarget();
    }
}
