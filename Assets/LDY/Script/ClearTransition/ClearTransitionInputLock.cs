using System;
using LDY.Flow;
using LDY.PlayerLocate;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.Script {
    // 클리어 후 노드 이동·번쩍임·도착(TV 켜짐) 연출 동안 플레이어 입력(Alt 등)을 PlayerInputLock으로 잠금. 일시정지 메뉴와 같은 토큰 방식
    // 연출 도중 씬이 바뀌어서(번쩍임 정점에서 활성화) 토큰이 옛 플레이어와 함께 사라짐
    // 그래서 새 씬이 열리면 옛 토큰 버리고, 연출 끝나기 전까지 새 플레이어를 찾는 대로 재잠금(Update에서 매 프레임 시도)
    // ESC 메뉴·Backspace 재시작은 SceneFlow.IsBusy가 막으니 여기선 제외. 시간 정지 없음(TimeFreeze 미사용)
    // 런타임 1회 생성 + 씬 유지. 연출 종료·비활성 시 토큰 반납
    public sealed class ClearTransitionInputLock : MonoBehaviour {
        private IDisposable _token;
        private bool _warned;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() {
            if (FindFirstObjectByType<ClearTransitionInputLock>() != null) return;
            var go = new GameObject("[LDY ClearTransition]");
            DontDestroyOnLoad(go);
            go.AddComponent<ClearTransitionInputLock>();
        }

        private void OnEnable() {
            ClearTransitionSignals.Changed += HandleChanged;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            if (ClearTransitionSignals.Active) TryAcquire();
        }

        private void OnDisable() {
            ClearTransitionSignals.Changed -= HandleChanged;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            Release();
        }

        private void HandleChanged(bool active) {
            if (active) {
                _warned = false;
                TryAcquire();
            }
            else {
                Release();
            }
        }

        // 옛 토큰은 오브젝트와 함께 무효 → 새 플레이어에 다시 걺
        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode) {
            if (mode != LoadSceneMode.Single || !ClearTransitionSignals.Active) return;
            Release();
        }

        // 스폰 전이거나 씬이 막 바뀐 프레임이면 다음 프레임에 재시도
        private void Update() {
            if (ClearTransitionSignals.Active && _token == null) TryAcquire();
        }

        private void TryAcquire() {
            if (_token != null) return;
            var player = PrimaryPlayerLocator.Find(this);
            var gate = player != null ? player.GetComponent<PlayerInputLock>() : null;
            if (gate != null) {
                _token = gate.Lock.Acquire();
                return;
            }

            if (_warned) return;
            _warned = true;
            Debug.LogWarning("[ClearTransition] PlayerInputLock이 붙은 플레이어를 아직 찾지 못했다. 찾을 때까지 매 프레임 다시 시도한다.");
        }

        private void Release() {
            _token?.Dispose();
            _token = null;
        }
    }
}
