using System.Diagnostics;
using JJB.Script.MovingBlock;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.StageFix {
    // 빌드에서 움직이는 발판이 처음부터 멈춰 있는 문제 보정
    // MovingBlock.OnEnable이 MovingBlockMotor.StartMoving()을 부르는데 모터 _rb는 모터 Awake에서 잡힘
    // 같은 오브젝트 안 Awake/OnEnable 순서는 미정(Script Execution Order 미설정)
    // MovingBlock이 먼저 깨면 StartMoving이 _rb == null로 리턴, 재호출이 없어 계속 멈춤
    // 에디터 Play와 빌드에서 순서가 다르게 나올 수 있음. 팀원 코드는 수정 안 하고,
    // 씬 로드 시 MovingBlock마다 부착해서 Start(모든 Awake/OnEnable 이후)에서 StartMoving 재호출
    // 이미 움직이는 모터는 트윈 Play()만 다시 불려서 변화 없음
    [DisallowMultipleComponent]
    public sealed class MovingBlockStartGuard : MonoBehaviour {
        private MovingBlock _block;
        private MovingBlockMotor _motor;
        private Rigidbody2D _rb;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register() {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) {
            foreach (var root in scene.GetRootGameObjects()) {
                // 꺼진 서브스테이지 발판도 켜질 때 같은 문제라 비활성 포함
                foreach (var block in root.GetComponentsInChildren<MovingBlock>(true)) {
                    if (!block.TryGetComponent(out MovingBlockStartGuard _))
                        block.gameObject.AddComponent<MovingBlockStartGuard>();
                }
            }
        }

        private void Awake() {
            _block = GetComponent<MovingBlock>();
            _motor = GetComponent<MovingBlockMotor>();
            _rb = GetComponent<Rigidbody2D>();
        }

        private void Start() {
            if (_block == null || _motor == null || !_block.isActiveAndEnabled)
                return;

            // _dir은 StartMoving이 실제 시작했을 때만 설정 → 0이면 OnEnable 시작 누락
            var missed = _motor.Dir == Vector2.zero;
            _motor.StartMoving();
            MoveDbg.Log($"{name} start missed={missed} dir={_motor.Dir} speed={_motor.MoveSpeed:0.###} pos={Pos()}" +
                        (missed ? " → StartMoving 재호출로 시작" : " (이미 움직이는 중)"));
        }

        private Vector2 Pos() => _rb != null ? _rb.position : (Vector2)transform.position;

#if DEVELOPMENT_BUILD && !UNITY_EDITOR
        private const float Interval = 0.5f;
        private float _nextLog;
        private Vector2 _lastPos;
        private bool _hasLast;

        private void Update() {
            if (Time.unscaledTime < _nextLog)
                return;
            _nextLog = Time.unscaledTime + Interval;

            var pos = Pos();
            var moved = _hasLast ? (pos - _lastPos).magnitude : 0f;
            _lastPos = pos;
            _hasLast = true;

            MoveDbg.Log($"{name} active={(_block != null && _block.isActiveAndEnabled)} speed={(_motor != null ? _motor.MoveSpeed : 0f):0.###} " +
                        $"pos={pos} moved={moved:0.####} reason={Reason(moved)}");
        }

        private string Reason(float moved) {
            if (_block == null || _motor == null) return "컴포넌트 없음";
            if (!_block.isActiveAndEnabled) return "MovingBlock 꺼짐";
            if (_motor.Dir == Vector2.zero) return "시작 안 됨(Dir=0)";
            if (Time.timeScale <= 0f) return "timeScale 0";
            if (_rb == null || !_rb.simulated) return "Rigidbody 시뮬레이션 꺼짐";
            if (moved < 0.0001f) return "멈춤(일시정지 스킬 고정 또는 장애물에 막힘)";
            return "이동 중";
        }
#endif
    }

    internal static class MoveDbg {
        [Conditional("DEVELOPMENT_BUILD")]
        public static void Log(string message) => UnityEngine.Debug.Log("[MoveDbg] " + message);
    }
}
