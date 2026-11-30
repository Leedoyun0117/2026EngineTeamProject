using DG.Tweening;
using HES.Script.Object;
using HTY._01.Scripts.Skill;
using JJB.Script;
using JJB.Script.MovingBlock;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class StopObjSkill_HTY : MonoBehaviour, ISkill_HTY
{
    private TargetSelector_HTY _targetSelector;
    private Camera _mainCam;

    private bool _isStop = false;
    private GameObject _stopObj;

    public SkillSo_HTY _skillSO { get; set; }
    public SkillState _skillState { get; set; }

    [Header("리지드 설정")]
    private Rigidbody2D _otherRb;
    private RigidbodyType2D _saveType;
    private Vector2 _saveDir;
    private float _saveAng;

    [Header("UI 및 월드 좌표 설정")]
    [SerializeField] private TextMeshProUGUI _countdownText; // 월드 캔버스 내의 텍스트
    [SerializeField] private Vector3 _textOffset = new Vector3(0f, 1.5f, 0f); // 오브젝트 기준 위쪽 오프셋 좌표

    private Coroutine _resetCoroutine;
    private Coroutine _countdownCoroutine;

    public void Init()
    {
        _mainCam = Camera.main;
        _targetSelector = GetComponentInParent<TargetSelector_HTY>();
        _skillState = SkillState.TimeStop;
        _skillSO = SkillManager_HTY.Instance._stateToSoDict[_skillState];

        if (_countdownText != null)
        {
            _countdownText.gameObject.SetActive(false);
        }
    }

    public bool CanUse()
    {
        if (_targetSelector == null)
            return false;
        Transform currentTarget = _targetSelector._currentTarget;

        if (currentTarget == null)
            return false;

        return true;
    }

    public void UseSkill()
    {
        if (!CanUse()) return;

        GameObject target = _targetSelector._currentTarget.gameObject;

        if (_isStop && _stopObj == target)
        {
            CancelAllCoroutines();
            ReSetObject(_stopObj);
            return;
        }

        StopObject(target);
    }

    private void StopObject(GameObject target)
    {
        if (_stopObj != null && _stopObj != target)
        {
            CancelAllCoroutines();
        }

        _resetCoroutine = StartCoroutine(Col(_stopObj != null ? _stopObj : target));
        _countdownCoroutine = StartCoroutine(CountdownRoutine());

        // [월드 좌표 계산 및 텍스트 위치 설정]
        if (_countdownText != null)
        {
            // 타겟의 월드 좌표 + 오프셋 좌표를 더해 텍스트 위치 지정
            _countdownText.transform.position = target.transform.position + _textOffset;
        }

        Rigidbody2D rb = target.GetComponent<Rigidbody2D>();

        if (rb != null)
        {
            _otherRb = rb;
            _saveDir = rb.linearVelocity;
            _saveAng = rb.angularVelocity;
            _saveType = rb.bodyType;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        _stopObj = target;
        target.transform.DOPause();

        ICanMove canMove = target.GetComponent<ICanMove>();
        if (canMove != null)
        {
            canMove.IsStop = true;
        }

        _isStop = true;

        if (target.TryGetComponent(out MovingBlockMotor mbm))
        {
            mbm.StopMoving();
        }
        if (target.TryGetComponent(out RotateBlock rB))
        {
            rB.StopObj();
            Debug.Log("멈춤");
        }

        if (target.transform.parent != null && target.transform.parent.parent != null)
        {
            if (target.transform.parent.parent.gameObject.TryGetComponent(out Guillotine gT))
            {
                gT.transform.DOPause();
            }
        }
    }

    private void ReSetObject(GameObject target)
    {
        if (target == null) return;

        Rigidbody2D targetRb = target.GetComponent<Rigidbody2D>();
        if (targetRb != null)
        {
            targetRb.bodyType = _saveType;
            targetRb.linearVelocity = _saveDir;
            targetRb.angularVelocity = _saveAng;
        }

        target.transform.DOPlay();

        ICanMove canMove = target.GetComponent<ICanMove>();
        if (canMove != null)
        {
            canMove.IsStop = false;
        }

        if (target.TryGetComponent<MovingBlockMotor>(out var mbm))
        {
            mbm.StartMoving();
        }
        if (target.TryGetComponent(out RotateBlock rB))
        {
            Debug.Log("멈춤X");
            rB.StartObj();
        }

        if (target.transform.parent != null && target.transform.parent.parent != null)
        {
            if (target.transform.parent.parent.gameObject.TryGetComponent(out Guillotine gT))
            {
                gT.transform.DOPlay();
            }
        }

        if (_stopObj == target)
        {
            _isStop = false;
            _stopObj = null;
            _otherRb = null;

            if (_countdownText != null)
            {
                _countdownText.gameObject.SetActive(false);
            }
        }
    }

    private bool IsVisible(GameObject target)
    {
        if (target == null) return false;

        Vector3 screenPos = _mainCam.WorldToViewportPoint(target.transform.position);

        return screenPos.z > 0 && screenPos.x >= 0 && screenPos.x <= 1 && screenPos.y >= 0 && screenPos.y <= 1;
    }

    private IEnumerator Col(GameObject target)
    {
        yield return new WaitForSeconds(5f);
        ReSetObject(target);
        _resetCoroutine = null;
    }

    private IEnumerator CountdownRoutine()
    {
        if (_countdownText == null) yield break;

        _countdownText.gameObject.SetActive(true);
        float timeLeft = 5f;

        while (timeLeft > 0f)
        {
            _countdownText.text = $"{Mathf.Ceil(timeLeft)}...";
            yield return null;
            timeLeft -= Time.deltaTime;
        }

        _countdownText.gameObject.SetActive(false);
        _countdownCoroutine = null;
    }

    private void CancelAllCoroutines()
    {
        if (_resetCoroutine != null)
        {
            StopCoroutine(_resetCoroutine);
            _resetCoroutine = null;
        }
        if (_countdownCoroutine != null)
        {
            StopCoroutine(_countdownCoroutine);
            _countdownCoroutine = null;
        }
        if (_countdownText != null)
        {
            _countdownText.gameObject.SetActive(false);
        }
    }

    public void Enter()
    {
        _isStop = false;
        _stopObj = null;
        CancelAllCoroutines();
        _saveType = RigidbodyType2D.Dynamic;
        _saveDir = Vector2.zero;
        _saveAng = 0;
    }

    public void Exit()
    {
        CancelAllCoroutines();
        _saveType = RigidbodyType2D.Dynamic;
        _saveDir = Vector2.zero;
        _saveAng = 0;
    }

    public void UpdateState()
    {
        if (_isStop && _stopObj != null)
        {
            if (!IsVisible(_stopObj))
            {
                ReSetObject(_stopObj);
            }
        }

        if (Keyboard.current.fKey.wasPressedThisFrame)
        {
            UseSkill();
        }

        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            _targetSelector.TargetDetectAndSelect(CanIf.CanStop);
        }
    }
}