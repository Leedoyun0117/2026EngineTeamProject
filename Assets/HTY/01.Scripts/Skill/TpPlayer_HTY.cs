using System.Collections.Generic;
using System.Linq;
using HTY._01.Scripts.Skill;
using UnityEngine;
using UnityEngine.InputSystem;

public class TpPlayer_HTY : MonoBehaviour, ISkill_HTY
{
    private List<TpObj_HTY> _sortedTargets = new();
    private int _currentIndex = -1;

    public SkillSo_HTY _skillSO { get; set; }
    public SkillState _skillState { get; set; }

    public bool CanUse() => true;

    public void Init()
    {
        _skillState = SkillState.Tp;
        _skillSO = SkillManager_HTY.Instance._stateToSoDict[_skillState];
    }

    public void Enter()
    {
        RefreshAndSortTargets();
    }

    public void Exit()
    {
        _sortedTargets.Clear();
        _currentIndex = -1;
    }

    public void UpdateState()
    {
        if (Keyboard.current.tabKey.wasPressedThisFrame)
        {
            UseSkill();
        }
    }

    public void UseSkill()
    {
        if (!CanUse()) return;

        // 씬의 TpObj_HTY 목록이 비어있거나 삭제된 게 있으면 다시 정렬
        if (_sortedTargets.Count == 0 || _sortedTargets.Any(t => t == null))
        {
            RefreshAndSortTargets();
            if (_sortedTargets.Count == 0) return;
        }

        // 다음 인덱스로 순환 (0 -> 1 -> 2 -> 0 ...)
        _currentIndex = (_currentIndex + 1) % _sortedTargets.Count;
        TpObj_HTY target = _sortedTargets[_currentIndex];

        Vector3 dest = target.TryGetComponent(out Collider2D col) ? col.bounds.center : target.transform.position;
        dest.z = transform.parent.position.z;

        transform.parent.position = dest;
        LDY.Audio.SkillUseSignal.Raise(LDY.Audio.Core.SfxKey.AbilityTab);
    }

    private void RefreshAndSortTargets()
    {
        Vector3 playerPos = transform.parent.position;

        _sortedTargets = FindObjectsByType<TpObj_HTY>(FindObjectsSortMode.None)
            .OrderBy(t =>
            {
                Vector3 pos = t.TryGetComponent(out Collider2D col) ? col.bounds.center : t.transform.position;
                return (pos - playerPos).sqrMagnitude;
            })
            .ToList();

        _currentIndex = -1;
    }
}
