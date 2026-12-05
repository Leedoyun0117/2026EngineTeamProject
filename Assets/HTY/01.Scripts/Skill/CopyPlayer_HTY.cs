using HTY._01.Scripts.Skill;
using JJB.Script.Player;
using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public class CopyPlayer_HTY : MonoBehaviour, ISkill_HTY
{
    [Header("CopySetting")]
    [SerializeField] private GameObject _playerPrefab;
    [SerializeField] private CinemachineCamera _cineCam;

    private bool _canCopy = true;
    private GameObject _currentCopyObj;
    private CopyState _currentState;

    private GameObject _playerObj;
    private GameObject _copyObj;
    private bool _isPlayerControll = true;

    public enum CopyState
    {
        Copy,
        Paste
    }

    public SkillSo_HTY _skillSO { get; set; }
    public SkillState _skillState { get; set; }

    public bool CanUse() => _canCopy && _copyObj == null;

    public void Init()
    {
        _playerObj = transform.parent.gameObject;
        _skillState = SkillState.Copy;
        _skillSO = SkillManager_HTY.Instance._stateToSoDict[_skillState];

        if (_cineCam == null)
        {
            _cineCam = FindFirstObjectByType<CinemachineCamera>();
        }
    }

    public void UseSkill()
    {
        if (!CanUse()) return;
        if (_copyObj != null)
        {
            Destroy(_copyObj);
            _copyObj = null;
        }

        Vector2 pointer = SkillManager_HTY.Instance.GetPointerPos();

        _currentCopyObj = Instantiate(_playerPrefab, pointer, Quaternion.identity);
        _copyObj = _currentCopyObj;

        _canCopy = false;
        _currentState = CopyState.Paste;

        _isPlayerControll = true;
        ApplyControlState();

        StartCoroutine(EnsureLockNextFrame());
    }

    private IEnumerator EnsureLockNextFrame()
    {
        yield return null;
        if (_copyObj != null)
        {
            ApplyControlState();
        }
    }

    public void Enter()
    {
        _canCopy = (_copyObj == null);
        _isPlayerControll = true;
        _currentState = (_copyObj == null) ? CopyState.Copy : CopyState.Paste;
        ApplyControlState();
        SkillManager_HTY.Instance._utilityCompo.OnPointer();
    }

    public void UpdateState()
    {
        if (_currentState == CopyState.Paste && (_copyObj == null || !_copyObj.activeInHierarchy))
        {
            HandleCopyDeath();
        }

        if (Keyboard.current.fKey.wasPressedThisFrame)
        {
            UseSkill();
        }
        else if (Keyboard.current.tabKey.wasPressedThisFrame)
        {
            if (_currentState == CopyState.Paste && _copyObj != null && _copyObj.activeInHierarchy)
            {
                _isPlayerControll = !_isPlayerControll;
                ApplyControlState();
            }
        }
    }

    private void ApplyControlState()
    {
        SetCharacterControl(_playerObj, _isPlayerControll);
        SetCharacterControl(_copyObj, !_isPlayerControll);

        UpdateCameraTarget();
    }

    private void SetCharacterControl(GameObject targetObj, bool isControl)
    {
        if (targetObj == null) return;

        if (targetObj.TryGetComponent(out JJBPlayerMovement moveCompo))
        {
            moveCompo.SetPlay(isControl);

            if (!isControl)
            {
                moveCompo.Move(0);
                moveCompo.Rb.linearVelocity = new Vector2(0f, moveCompo.Rb.linearVelocity.y);
                moveCompo.Rb.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
            }
            else
            {
                moveCompo.Rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            }
        }

        if (targetObj.TryGetComponent(out PlayerInput playerInput))
        {
            playerInput.enabled = isControl;
        }
    }

    private void UpdateCameraTarget()
    {
        if (_cineCam == null) return;

        if (_isPlayerControll && _playerObj != null)
        {
            _cineCam.Target.TrackingTarget = _playerObj.transform;
        }
        else if (!_isPlayerControll && _copyObj != null)
        {
            _cineCam.Target.TrackingTarget = _copyObj.transform;
        }
    }

    private void HandleCopyDeath()
    {
        _currentCopyObj = null;
        _copyObj = null;
        _canCopy = true;
        _currentState = CopyState.Copy;

        _isPlayerControll = true;
        ApplyControlState();
    }

    public void Exit()
    {
        if (_currentCopyObj != null)
        {
            Destroy(_currentCopyObj);
        }

        _currentCopyObj = null;
        _copyObj = null;

        _isPlayerControll = true;
        SetCharacterControl(_playerObj, true);

        _canCopy = true;
        UpdateCameraTarget();

        SkillManager_HTY.Instance._utilityCompo.OffPointer();
        _currentState = CopyState.Copy;
    }
}
