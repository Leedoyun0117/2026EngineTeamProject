using HTY._01.Scripts.Skill;
using UnityEngine;
using UnityEngine.InputSystem;

public class ReScaleObjSkill_HTY : MonoBehaviour, ISkill_HTY
{
    private TargetSelector_HTY _targetSelector;
    public SkillSo_HTY _skillSO { get; set; }
    public SkillState _skillState { get; set; }


    public void Init()
    {
        _targetSelector = GetComponentInParent<TargetSelector_HTY>();
        _skillState = SkillState.ReSizeObj;
        _skillSO = SkillManager_HTY.Instance._stateToSoDict[_skillState];
    }

    public bool CanUse()
    {
        if (_targetSelector == null)
            return false;
        Transform currentTarget = _targetSelector._currentTarget;
        if (currentTarget == null)
            return false;
        return currentTarget.TryGetComponent<ReScaleObject_HTY>(out _);//_는 그냥 가져올수있는지만 확인할거라 썼음
    }

    public void UseSkill()
    {
        if (!CanUse())
            return;

        Transform target = _targetSelector._currentTarget;

        if (target.TryGetComponent(out ReScaleObject_HTY reScale))
        {

            float size = 1;
            switch (reScale.CurrentState)
            {
                case ReScaleObject_HTY.ScaleState.Small:
                    size = reScale._smallScale;
                    break;
                case ReScaleObject_HTY.ScaleState.Normal:
                    size = 1;
                    break;
                case ReScaleObject_HTY.ScaleState.Large:
                    size = size = reScale._largeScale;
                    break;
            }

            Collider2D[] Coll = Physics2D.OverlapBoxAll(target.transform.position, new Vector2(size,size),0);

            foreach (var item in Coll)
            {
                Debug.Log(item.gameObject);

                if (reScale._notStuck.Contains(item.gameObject))
                {
                    Debug.Log("크기조절 불가");
                    return;
                }
            }

            reScale.ChangeScale();
            LDY.Audio.SkillUseSignal.Raise(LDY.Audio.Core.SfxKey.AbilityZoom); // 크기 변경 성공(막힘·대상 없음이면 위에서 return)
            _targetSelector.ExitTarget();
        }
    }

    public void Enter()
    {
    }

    public void UpdateState()
    {
        if(Keyboard.current.cKey.wasPressedThisFrame)
            UseSkill();
        if (Keyboard.current.rKey.wasPressedThisFrame)
            _targetSelector.TargetDetectAndSelect(CanIf.CanResize);
    }

    public void Exit()
    {
        _targetSelector.ExitTarget();
        // 능력을 해제하면(Q 또는 다른 UI 흡수) 크기를 바꾼 모든 물체가 원래 크기로 돌아간다.
        ReScaleObject_HTY.RestoreAll();
    }
}