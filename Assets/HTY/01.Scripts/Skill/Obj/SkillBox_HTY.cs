using System;
using System.Collections;
using JJB.Script.Player;
using JJB.Script.Player.Interface;
using UnityEngine;

namespace HTY._01.Scripts.Skill.Obj
{
    public class SkillBox_HTY : JJBAbsorbable
    {
        public SkillSo_HTY _myskill;
        private bool _isAbsorbed = false;

        private void OnEnable()
        {
            // 상자가 필드에 생성되자마자 0.3초 동안 물리/트리거 감지를 아예 꺼버림
            StartCoroutine(EnableColliderDelay());
        }

        private IEnumerator EnableColliderDelay()
        {
            SetColliders(false);
            yield return new WaitForSeconds(0.3f);
            if (!_isAbsorbed)
                SetColliders(true);
        }

        private void SetColliders(bool state)
        {
            foreach (var col2D in GetComponentsInChildren<Collider2D>())
                col2D.enabled = state;
            foreach (var col3D in GetComponentsInChildren<Collider>())
                col3D.enabled = state;
        }

        public override bool Absorb(JJBPlayerAbsorb target)
        {
            if (_isAbsorbed)
                return false;

            try
            {
                if (SkillManager_HTY.Instance.ChangeSkillState(_myskill))
                {
                    _isAbsorbed = true;
                    SetColliders(false); // 즉시 모든 콜라이더 비활성화
                    gameObject.SetActive(false); // Destroy 전에 즉시 비활성화하여 중복 감지 100% 차단
                    Destroy(gameObject);
                    return true;
                }

                return false;
            }
            catch (NullReferenceException)
            {
                return false;
            }
        }
    }
}
