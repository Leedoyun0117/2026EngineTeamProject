using HTY._01.Scripts.Skill;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

public class CursorLighting_HTY : MonoBehaviour, ISkill_HTY
{
    private Light2D _light;
    private bool _isLight;

    public SkillSo_HTY _skillSO { get; set; }
    public SkillState _skillState { get; set; }


    public void Init()
    {
        _light = transform.parent.gameObject.GetComponentInChildren<Light2D>();
        _skillState = SkillState.Luminosity;
        _skillSO = SkillManager_HTY.Instance._stateToSoDict[_skillState];
    }

    public bool CanUse() => true;

    public void UseSkill()
    {
        if (CanUse())
        {
            _light.pointLightInnerRadius = _isLight ? 0.7f : 3f;
            _light.pointLightOuterRadius = _isLight ? 2f : 6f;
            _isLight = !_isLight;
            LDY.Audio.SkillUseSignal.Raise(LDY.Audio.Core.SfxKey.AbilityLight);
        }
    }

    public void Enter()
    {
        _isLight = false;
        _light.pointLightInnerRadius = 0.7f;
        _light.pointLightOuterRadius = 2f;
    }

    public void UpdateState()
    {
        if (Keyboard.current.cKey.wasPressedThisFrame)
        {
            UseSkill();
        }
    }

    public void Exit()
    {
        _light.pointLightInnerRadius = 0.7f;
        _light.pointLightOuterRadius = 2f;
        _isLight = false;
    }
}
