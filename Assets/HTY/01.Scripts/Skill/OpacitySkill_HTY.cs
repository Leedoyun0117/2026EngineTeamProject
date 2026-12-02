using HTY._01.Scripts.Skill;
using UnityEngine;
using UnityEngine.InputSystem;

public class OpacitySkill_HTY : MonoBehaviour, ISkill_HTY
{
    private TargetSelector_HTY _targetSelector;
    private bool _isOpacity;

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
        if (CanUse())
        {
            Color _targetColor = _targetSelector._currentTarget.gameObject.GetComponent<SpriteRenderer>().color;
            _targetColor.a = _isOpacity ? 1 : 0.5f;
            _targetSelector._currentTarget.gameObject.GetComponent<SpriteRenderer>().color = _targetColor;
            _isOpacity = !_isOpacity;
            _targetSelector.ExitTarget();
        }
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
