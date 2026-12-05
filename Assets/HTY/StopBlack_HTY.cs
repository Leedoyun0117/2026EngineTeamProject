using LDY.StageFix;
using LDY.StageFix.Core;
using UnityEngine;

// 신호(버튼)로 사라지는 문 중 일시정지로 고정할 수 있는 것.
// 고정된 동안은 신호가 와도 사라지지 않고, 고정이 풀리면 그때 신호 상태를 따른다
// (버튼이 이미 눌렸다면 그 순간 사라진다). 우선순위 규칙은 LDY.StageFix.Core.PauseSignalGate.
public class StopBlack_HTY : MonoBehaviour
{
    // NormalBtnofCanon_HTY가 읽는 값: true면 버튼이 이 문을 끄지 않는다.
    public bool _isStop = false;

    private const float PollSeconds = 0.1f;

    private readonly PauseSignalGate _gate = new();
    private float _nextPoll;

    public bool IsHeld => _gate.Held;

    private void Awake()
    {
        // 콜라이더만 있는 투명 부모(벽 덩어리)면 하이라이트가 보이는 자식 그림에 나타나게 한다.
        if (HighlightMirror.NeedsMirror(gameObject) && GetComponent<HighlightMirror>() == null)
            gameObject.AddComponent<HighlightMirror>();
    }

    // 일시정지 능력이 이 문을 고정한다.
    public void Hold()
    {
        _gate.SetSignal(ButtonSignalProbe.IsSignalOn(gameObject));
        _gate.Hold();
        _isStop = true;
        FixDbg.Log("stop-wall hold obj=" + name + " signalOn=" + _gate.SignalOn);
    }

    // 고정이 풀린다. 이미 신호가 왔다면 이 순간 사라진다.
    public void Release()
    {
        if (!_gate.Held)
        {
            _isStop = false;
            return;
        }

        _gate.SetSignal(ButtonSignalProbe.IsSignalOn(gameObject));
        bool hideNow = _gate.Release();
        _isStop = false;
        FixDbg.Log("stop-wall release obj=" + name + " signalOn=" + _gate.SignalOn + " -> " + (hideNow ? "hide now" : "stay"));
        if (hideNow)
            gameObject.SetActive(false);
    }

    private void Update()
    {
        if (!_gate.Held || Time.unscaledTime < _nextPoll)
            return;

        _nextPoll = Time.unscaledTime + PollSeconds;
        bool before = _gate.SignalOn;
        _gate.SetSignal(ButtonSignalProbe.IsSignalOn(gameObject));
        if (_gate.SignalOn && !before)
            FixDbg.Log("stop-wall kept by pause (signal arrived while held) obj=" + name);
    }

}
