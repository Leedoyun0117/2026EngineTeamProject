using LDY.Script;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HTY._01.Scripts.Skill
{
    public class SkillManager_HTY : MonoBehaviour
    {
        public static SkillManager_HTY Instance { get; private set; }
        public event Action OnSkillDropped;

        public List<ISkill_HTY> _skillList = new();
        public Dictionary<SkillSo_HTY, ISkill_HTY> _skillDict = new();
        public Dictionary<SkillState, SkillSo_HTY> _stateToSoDict = new();
        private SkillSo_HTY _currentSkill;
        public SkillSo_HTY CurrentSkill => _currentSkill;
        public event Action<SkillSo_HTY, SkillSo_HTY> SkillChanged;
        public SkillListSo_HTY _skillSoList;
        public Utility_HTY _utilityCompo;
        private PlayerAbilityGate _playerAbilityGate;

        // 딜레이 및 동시 입력 제어용 변수
        private bool _canChangeSkill = true;
        private Coroutine _delayCoroutine;
        private int _lastActionFrame = -1;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }

            _playerAbilityGate = GetComponent<PlayerAbilityGate>();
        }

        private void Start()
        {
            _utilityCompo = GetComponent<Utility_HTY>();
            SetStateDict();
            StartCoroutine(Init());
        }

        public void SetStateDict()
        {
            _stateToSoDict.Clear();
            if (_skillSoList != null && _skillSoList._stateList != null && _skillSoList._skillSoList != null)
            {
                int count = Mathf.Min(_skillSoList._stateList.Count, _skillSoList._skillSoList.Count);
                for (int i = 0; i < count; i++)
                {
                    var state = _skillSoList._stateList[i];
                    var so = _skillSoList._skillSoList[i];
                    if (!_stateToSoDict.ContainsKey(state))
                    {
                        _stateToSoDict.Add(state, so);
                    }
                }
            }
        }

        private IEnumerator Init()
        {
            yield return new WaitForSeconds(0.2f);

            _skillList.Clear();
            _skillList = GetComponentsInChildren<ISkill_HTY>().ToList();

            foreach (var s in _skillList)
            {
                s.Init();
            }

            _skillDict.Clear();
            foreach (var v in _skillSoList._skillSoList)
            {
                foreach (var s in _skillList)
                {
                    if (v == s._skillSO)
                    {
                        _skillDict[v] = s;
                        break;
                    }
                }
            }
        }

        private void Update()
        {
            if (!_playerAbilityGate.CanUseAbilities) return;

            if (_currentSkill != null)
                _skillDict[_currentSkill].UpdateState();

            if (_currentSkill == null) return;

            if (Keyboard.current.qKey.wasPressedThisFrame)
                SkillDrop();
        }

        public bool ChangeSkillState(SkillSo_HTY changeSkill)
        {
            // 딜레이 중이거나, 이미 스킬이 있거나, 같은 프레임에 이미 다른 행동(드랍)을 했다면 차단
            if (!_canChangeSkill || _currentSkill != null || _lastActionFrame == Time.frameCount)
                return false;

            if (changeSkill == null)
                return false;

            _lastActionFrame = Time.frameCount;

            var previousSkill = _currentSkill;
            _currentSkill = changeSkill;

            _skillDict[_currentSkill].Enter();
            StartSkillDelay();

            SkillChanged?.Invoke(previousSkill, _currentSkill);
            return true;
        }

        public void SkillDrop()
        {
            // 딜레이 중이거나, 스킬이 없거나, 같은 프레임에 이미 다른 행동(습득)을 했다면 차단
            if (!_canChangeSkill || _currentSkill == null || _lastActionFrame == Time.frameCount)
                return;

            _lastActionFrame = Time.frameCount;

            SkillSo_HTY droppedSkill = _currentSkill;

            if (_skillDict.TryGetValue(droppedSkill, out ISkill_HTY skill))
                skill.Exit();

            if (droppedSkill.prefab != null)
            {
                Vector2 SpawnPos = new Vector2(transform.position.x, transform.position.y + 0.5f);
                Instantiate(droppedSkill.prefab, SpawnPos, Quaternion.identity);
            }

            _currentSkill = null;
            SkillChanged?.Invoke(droppedSkill, null);

            OnSkillDropped?.Invoke();

            StartSkillDelay();
        }

        private void StartSkillDelay()
        {
            if (_delayCoroutine != null)
                StopCoroutine(_delayCoroutine);

            _delayCoroutine = StartCoroutine(SkillDelayRoutine());
        }

        private IEnumerator SkillDelayRoutine()
        {
            _canChangeSkill = false;
            yield return new WaitForSeconds(0.3f);
            _canChangeSkill = true;
            _delayCoroutine = null;
        }

        public Vector2 GetPointerPos() => _utilityCompo.Pointer_HTY.transform.position;
    }
}
