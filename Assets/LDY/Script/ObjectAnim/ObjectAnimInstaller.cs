using LDY.Script;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.ObjectAnim {
    // 씬이 로드될 때 팀원 프리팹을 건드리지 않고 필요한 오브젝트에 그림 드라이버를 붙인다.
    // 팀원 컴포넌트는 타입 이름 문자열로만 찾고(어셈블리 참조 없음), 이미 붙어 있으면 다시 붙이지 않는다.
    internal static class ObjectAnimInstaller {
        private static ObjectClipLibrary _library;
        private static bool _warned;

        public static bool Quitting { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Hook() {
            _library = null;
            _warned = false;
            Quitting = false;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Application.quitting -= OnQuitting;
            Application.quitting += OnQuitting;
        }

        // 처음 열린 씬은 sceneLoaded를 놓칠 수 있어 한 번 더 확인한다(중복 부착은 막혀 있다).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InstallFirstScene() => Install(SceneManager.GetActiveScene());

        private static void OnQuitting() => Quitting = true;

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Install(scene);

        private static void Install(Scene scene) {
            if (!scene.IsValid() || !scene.isLoaded) return;
            if (!TryLoadLibrary(out var library)) return;

            var presses = 0;
            var fades = 0;
            var levers = 0;

            // 팀원 컴포넌트가 붙은 오브젝트(버튼, 레버, LRDoor)
            foreach (var behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
                if (behaviour == null || behaviour.gameObject.scene != scene) continue;
                ObjectAnimDbg.Inspect(behaviour, library);
                var key = ComponentKey(behaviour.GetType());
                if (key == null) continue;
                if (!behaviour.TryGetComponent<SpriteRenderer>(out var sr)) continue;
                if (!library.TryFind(sr.sprite, out var art)) continue;
                if (!ObjectAnimRules.TryMatch(key, art.artId, out var rule)) continue;

                if (rule.IsToggle) {
                    if (AttachLever(library, art, rule, sr, behaviour)) levers++;
                }
                else if (rule.IsPulse) {
                    if (AttachPulse(library, art, rule, sr)) levers++;
                }
                else if (rule.IsPhase) {
                    if (AttachPhase(library, art, rule, sr, behaviour)) levers++;
                }
                else if (rule.IsPress) {
                    if (AttachPress(library, art, rule, sr)) presses++;
                }
                else if (AttachFade(library, art, rule, sr)) {
                    fades++;
                }
            }

            // 스크립트가 없어 그림으로만 찾는 오브젝트(신호 블록·바닥, 나무 행 블록)
            foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
                if (sr == null || sr.gameObject.scene != scene) continue;
                if (!library.TryFind(sr.sprite, out var art)) continue;
                if (!ObjectAnimRules.TryMatch(null, art.artId, out var rule)) continue;
                if (AttachFade(library, art, rule, sr)) fades++;
            }

            ObjectAnimDbg.Flush(scene);
            if (presses + fades + levers > 0)
                Debug.Log($"[ObjectAnim] {scene.name}: 버튼 {presses}개, 레버 {levers}개, 사라짐/나타남 {fades}개 연결");
        }

        // 규칙 표에 있는 컴포넌트만 키를 돌려준다. 풀 네임을 먼저 보고(레버: For2_2.Switch와 구분), 없으면 짧은 이름을 본다.
        private static string ComponentKey(System.Type type) {
            if (ObjectAnimRules.UsesComponentType(type.FullName)) return type.FullName;
            return ObjectAnimRules.UsesComponentType(type.Name) ? type.Name : null;
        }

        private static bool AttachLever(ObjectClipLibrary library, ObjectClipLibrary.ArtData art, ObjectAnimRule rule,
            SpriteRenderer sr, Component switchComponent) {
            var go = sr.gameObject;
            if (go.TryGetComponent<LeverSpriteDriver>(out _)) return false;
            if (!library.TryGetClip(art, rule.ToggleClip(false), out var off) || !library.TryGetClip(art, rule.ToggleClip(true), out var on))
                return false;

            go.AddComponent<LeverSpriteDriver>().Configure(sr, rule, switchComponent, off, on);
            return true;
        }

        private static bool AttachPhase(ObjectClipLibrary library, ObjectClipLibrary.ArtData art, ObjectAnimRule rule,
            SpriteRenderer sr, Component component) {
            var go = sr.gameObject;
            if (go.TryGetComponent<LockSwitchSpriteDriver>(out _)) return false;
            if (!(component is LDY.LockSwitch.HorizontalLockSwitch lockSwitch)) return false;
            if (!library.TryGetClip(art, rule.Idle, out var off) || !library.TryGetClip(art, rule.Appear, out var lit)
                || !library.TryGetClip(art, rule.Pressed, out var pressed))
                return false;

            go.AddComponent<LockSwitchSpriteDriver>().Configure(sr, lockSwitch, off, lit, pressed);
            return true;
        }

        private static bool AttachPulse(ObjectClipLibrary library, ObjectClipLibrary.ArtData art, ObjectAnimRule rule, SpriteRenderer sr) {
            var go = sr.gameObject;
            if (go.TryGetComponent<PulseSpriteDriver>(out _)) return false;
            if (!library.TryGetClip(art, rule.ToggleClip(false), out var off) || !library.TryGetClip(art, rule.ToggleClip(true), out var on))
                return false;

            go.AddComponent<PulseSpriteDriver>().Configure(sr, rule, off, on);
            return true;
        }

        private static bool AttachPress(ObjectClipLibrary library, ObjectClipLibrary.ArtData art, ObjectAnimRule rule,
            SpriteRenderer sr) {
            var go = sr.gameObject;
            if (go.TryGetComponent<PressSpriteDriver>(out _)) return false;
            if (!library.TryGetClip(art, rule.Idle, out var idle) || !library.TryGetClip(art, rule.Pressed, out var pressed))
                return false;

            go.AddComponent<PressSpriteDriver>().Configure(sr, rule, idle, pressed);
            return true;
        }

        private static bool AttachFade(ObjectClipLibrary library, ObjectClipLibrary.ArtData art, ObjectAnimRule rule,
            SpriteRenderer sr) {
            var go = sr.gameObject;
            if (go.TryGetComponent<VisibilityFxDriver>(out _)) return false;
            // 이미 Animator가 스프라이트를 쥐고 있으면 덮어쓰지 않는다.
            if (go.TryGetComponent<Animator>(out var animator) && animator.enabled) return false;
            if (!library.TryGetClip(art, rule.Idle, out var on) || !library.TryGetClip(art, rule.Disappear, out var disappear))
                return false;

            library.TryGetClip(art, rule.Appear, out var appear); // 없으면 나타남 효과만 생략
            go.AddComponent<VisibilityFxDriver>().Configure(sr, on, appear, disappear, go.activeInHierarchy);
            return true;
        }

        private static bool TryLoadLibrary(out ObjectClipLibrary library) {
            if (_library == null)
                _library = Resources.Load<ObjectClipLibrary>(ObjectClipLibrary.ResourcePath);

            library = _library;
            if (library != null) return true;
            if (!_warned) {
                _warned = true;
                Debug.LogWarning("[ObjectAnim] Resources/" + ObjectClipLibrary.ResourcePath +
                                 " 가 없어 오브젝트 애니메이션 연결을 건너뜀. LDY/ObjectAnim/Build Library 실행 필요");
            }

            return false;
        }
    }
}
