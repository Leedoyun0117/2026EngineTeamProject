using HTY._01.Scripts.Skill;
using JJB.Script.Player;
using LDY.Flow;
using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public class CopyPlayer_HTY : MonoBehaviour, ISkill_HTY
{
    [Header("CopySetting")]
    [SerializeField] private GameObject _playerPrefab;
    [SerializeField] private CinemachineCamera _cineCam;

    [Header("Input Setting")]
    [SerializeField] private Key _cancelKey = Key.X;

    [SerializeField] private float _minOffset = -2f;
    [SerializeField] private float _maxOffset = 2f;
    [SerializeField] private float _moveSpeed = 5f;
    [SerializeField] private Color _ghostColor = new Color(0.3f, 0.8f, 1f, 0.55f);

    [SerializeField] private Color _invalidGhostColor = new Color(1f, 0.25f, 0.25f, 0.65f);
    [Range(0.3f, 0.98f)]
    [SerializeField] private float _overlapCheckScale = 0.75f;

    private GameObject _ghostObj;
    private SpriteRenderer _ghostRenderer;
    private float _currentOffset = 0f;
    private bool _isPlacementValid = true;

    private bool _canCopy = true;
    private GameObject _currentCopyObj;
    private CopyState _currentState;

    private GameObject _playerObj;
    private Collider2D _playerCollider;
    private ContactFilter2D _obstacleFilter;
    private readonly Collider2D[] _overlapBuffer = new Collider2D[8];

    private GameObject _copyObj;
    private bool _isPlayerControll = true;

    public enum CopyState
    {
        Idle,
        Placing,
        Paste
    }

    public SkillSo_HTY _skillSO { get; set; }
    public SkillState _skillState { get; set; }

    public bool CanUse() => _canCopy && _copyObj == null;

    public void Init()
    {
        _playerObj = transform.parent.gameObject;
        _playerCollider = _playerObj.GetComponent<Collider2D>();

        _skillState = SkillState.Copy;
        _skillSO = SkillManager_HTY.Instance._stateToSoDict[_skillState];

        _obstacleFilter = new ContactFilter2D();
        _obstacleFilter.useTriggers = false;
        _obstacleFilter.SetLayerMask(Physics2D.GetLayerCollisionMask(_playerObj.layer));

        if (_cineCam == null)
        {
            _cineCam = FindFirstObjectByType<CinemachineCamera>();
        }

        CreateGhostObject();
    }

    private void CreateGhostObject()
    {
        if (_ghostObj != null) return;

        _ghostObj = new GameObject("CopyPreviewGhost");
        _ghostRenderer = _ghostObj.AddComponent<SpriteRenderer>();
        _ghostRenderer.color = _ghostColor;

        _ghostObj.SetActive(false);
    }

    private void SyncGhostPoseWithPlayer()
    {
        if (_ghostObj == null || _ghostRenderer == null || _playerObj == null) return;

        SpriteRenderer playerSr = _playerObj.GetComponentInChildren<SpriteRenderer>();
        if (playerSr != null)
        {
            _ghostRenderer.sprite = playerSr.sprite;
            _ghostRenderer.flipX = playerSr.flipX;
            _ghostRenderer.flipY = playerSr.flipY;
            _ghostRenderer.sortingLayerID = playerSr.sortingLayerID;
            _ghostRenderer.sortingOrder = playerSr.sortingOrder + 10;
            _ghostRenderer.color = _ghostColor;

            _ghostObj.transform.localScale = playerSr.transform.lossyScale;
        }
    }

    private void StartPlacingMode()
    {
        if (_ghostObj == null) CreateGhostObject();

        _currentState = CopyState.Placing;
        _currentOffset = 0f;

        SetCharacterControl(_playerObj, false);

        if (_ghostObj != null)
        {
            SyncGhostPoseWithPlayer();
            _ghostObj.SetActive(true);
            UpdateGhostPosition();
        }
    }

    private void CancelPlacingMode()
    {
        _currentState = CopyState.Idle;
        _currentOffset = 0f;

        if (_ghostObj != null)
        {
            _ghostObj.SetActive(false);
        }

        ApplyControlState();
    }

    public void UseSkill()
    {
        if (!CanUse()) return;
        if (!_isPlacementValid) return;

        if (_copyObj != null)
        {
            Destroy(_copyObj);
            _copyObj = null;
        }

        Vector2 spawnPos = (Vector2)_playerObj.transform.position + new Vector2(_currentOffset, 0f);

        _currentCopyObj = Instantiate(_playerPrefab, spawnPos, Quaternion.identity);
        _copyObj = _currentCopyObj;

        ConfigureCopyAsNonGoal(_copyObj);

        _canCopy = false;
        _currentState = CopyState.Paste;

        if (_ghostObj != null)
        {
            _ghostObj.SetActive(false);
        }

        _isPlayerControll = true;
        ApplyControlState();

        StartCoroutine(EnsureLockNextFrame());
    }

    private void ConfigureCopyAsNonGoal(GameObject copyObj)
    {
        if (copyObj == null) return;

        copyObj.tag = "Player";

        foreach (var comp in copyObj.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (comp == null) continue;
            string typeName = comp.GetType().Name;
            if (typeName.Contains("Primary"))
            {
                Destroy(comp);
            }
        }

        Collider2D[] copyColliders = copyObj.GetComponentsInChildren<Collider2D>(true);
        StageGoal[] goals = FindObjectsByType<StageGoal>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (var goal in goals)
        {
            if (goal == null) continue;
            Collider2D[] goalColliders = goal.GetComponentsInChildren<Collider2D>(true);

            foreach (var cCol in copyColliders)
            {
                foreach (var gCol in goalColliders)
                {
                    if (cCol != null && gCol != null)
                    {
                        Physics2D.IgnoreCollision(cCol, gCol, true);
                    }
                }
            }
        }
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
        if (_ghostObj == null) CreateGhostObject();

        _canCopy = (_copyObj == null);
        _isPlayerControll = true;
        _currentState = (_copyObj == null) ? CopyState.Idle : CopyState.Paste;
        _currentOffset = 0f;

        if (_ghostObj != null)
        {
            _ghostObj.SetActive(false);
        }

        ApplyControlState();
    }

    public void UpdateState()
    {
        if (_currentState == CopyState.Paste && (_copyObj == null || !_copyObj.activeInHierarchy))
        {
            HandleCopyDeath();
        }

        if (_currentState == CopyState.Placing)
        {
            HandleOffsetInput();
            UpdateGhostPosition();

            bool isCancelPressed = Keyboard.current[_cancelKey].wasPressedThisFrame ||
                                   (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame);

            if (isCancelPressed)
            {
                CancelPlacingMode();
                return;
            }
        }

        if (Keyboard.current.cKey.wasPressedThisFrame)
        {
            if (_currentState == CopyState.Idle && CanUse())
            {
                StartPlacingMode();
            }
            else if (_currentState == CopyState.Placing)
            {
                UseSkill();
            }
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

    private void HandleOffsetInput()
    {
        float inputDir = 0f;

        if (Keyboard.current.aKey.isPressed) inputDir -= 1f;
        if (Keyboard.current.dKey.isPressed) inputDir += 1f;

        if (inputDir != 0f)
        {
            _currentOffset += inputDir * _moveSpeed * Time.deltaTime;
            _currentOffset = Mathf.Clamp(_currentOffset, _minOffset, _maxOffset);
        }
    }

    private void UpdateGhostPosition()
    {
        if (_ghostObj == null || _playerObj == null) return;

        Vector2 targetPos = (Vector2)_playerObj.transform.position + new Vector2(_currentOffset, 0f);
        _ghostObj.transform.position = targetPos;

        _isPlacementValid = CheckPlacementValid(targetPos);

        if (_ghostRenderer != null)
        {
            _ghostRenderer.color = _isPlacementValid ? _ghostColor : _invalidGhostColor;
        }
    }

    private bool CheckPlacementValid(Vector2 targetPos)
    {
        if (_playerCollider == null) return true;

        Vector2 centerOffset = (Vector2)_playerCollider.bounds.center - (Vector2)_playerObj.transform.position;
        Vector2 checkCenter = targetPos + centerOffset;
        Vector2 checkSize = (Vector2)_playerCollider.bounds.size * _overlapCheckScale;

        int hitCount = Physics2D.OverlapBox(checkCenter, checkSize, 0f, _obstacleFilter, _overlapBuffer);
        for (int i = 0; i < hitCount; i++)
        {
            Collider2D hit = _overlapBuffer[i];
            if (hit == null) continue;
            if (hit.transform.IsChildOf(_playerObj.transform)) continue;

            return false;
        }

        return true;
    }

    private void ApplyControlState()
    {
        if (_currentState == CopyState.Placing)
        {
            SetCharacterControl(_playerObj, false);
            return;
        }

        if (_currentState == CopyState.Idle)
        {
            SetCharacterControl(_playerObj, true);
            UpdateCameraTarget();
            return;
        }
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
        _currentState = CopyState.Idle;
        _currentOffset = 0f;
        if (_ghostObj != null)
        {
            _ghostObj.SetActive(false);
        }
        _isPlayerControll = true;
        ApplyControlState();
    }
    public void Exit()
    {
        if (_currentCopyObj != null)
        {
            Destroy(_currentCopyObj);
        }
        if (_ghostObj != null)
        {
            _ghostObj.SetActive(false);
        }
        _currentCopyObj = null;
        _copyObj = null;
        _isPlayerControll = true;
        SetCharacterControl(_playerObj, true);
        _canCopy = true;
        UpdateCameraTarget();
        _currentState = CopyState.Idle;
    }
    private void OnDestroy()
    {
        if (_ghostObj != null)
        {
            Destroy(_ghostObj);
        }
    }
}