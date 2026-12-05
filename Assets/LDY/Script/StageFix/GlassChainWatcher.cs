using System.Collections;
using System.Collections.Generic;
using LDY.Audio;
using LDY.Audio.Core;
using LDY.StageFix.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.StageFix {
    // 유리 바닥 연쇄 파괴. 포탄이 유리 한 칸을 깨면(Destroy) 그 칸과 같은 줄로 이어진 유리 전체가
    // 가까운 칸부터 칸마다 짧은 간격(interval, 기본 0.04초)으로 차례로 깨진다. 이어짐 판정은 같은 줄에서 1칸 이내(GlassChainPlanner).
    // 포탄 코드(HES Bullet)는 고치지 않는다: 씬마다 이 감시자 하나가 Glass 태그 칸을 지켜보다가 사라진 칸을 발견하면 연쇄를 시작한다.
    // (OnDestroy를 쓰지 않으므로 씬 전환·종료 때 일어나는 파괴로는 연쇄가 시작되지 않는다.)
    public sealed class GlassChainWatcher : MonoBehaviour {
        public const string GlassTag = "Glass";

        private struct Entry {
            public GameObject Go;
            public Vector2 Pos;
            public bool Chained;
        }

        [SerializeField, Min(0f)] private float interval = GlassChainPlanner.DefaultInterval;
        [SerializeField, Min(0.1f)] private float pitch = 1f;
        [SerializeField, Min(0f)] private float rowTolerance = 0.25f;

        private readonly List<Entry> _entries = new List<Entry>();

        public void Track(IEnumerable<GameObject> glass) {
            foreach (var go in glass) {
                var p = go.transform.position;
                _entries.Add(new Entry { Go = go, Pos = new Vector2(p.x, p.y) });
            }
        }

        public int Count => _entries.Count;

        private void Update() {
            for (var i = _entries.Count - 1; i >= 0; i--) {
                var entry = _entries[i];
                if (entry.Go != null)
                    continue;

                _entries.RemoveAt(i);
                if (entry.Chained)
                    continue;

                SfxPlayer.Play(SfxKey.GlassBreak);
                StartChain(entry.Pos);
            }
        }

        private void StartChain(Vector2 origin) {
            var alive = new List<int>();
            var positions = new List<CellPos>();
            for (var i = 0; i < _entries.Count; i++) {
                if (_entries[i].Go == null || _entries[i].Chained)
                    continue;
                alive.Add(i);
                positions.Add(new CellPos(_entries[i].Pos.x, _entries[i].Pos.y));
            }

            positions.Add(new CellPos(origin.x, origin.y));
            var steps = GlassChainPlanner.Plan(positions, positions.Count - 1, pitch, rowTolerance, interval);
            if (steps.Count == 0)
                return;

            FixDbg.Log("glass chain start origin=(" + origin.x.ToString("0.0") + "," + origin.y.ToString("0.0") + ") cells=" + steps.Count + " interval=" + interval);
            foreach (var step in steps) {
                var index = alive[step.Index];
                var entry = _entries[index];
                entry.Chained = true;
                _entries[index] = entry;
                StartCoroutine(BreakAfter(entry.Go, step.Delay));
            }
        }

        private static IEnumerator BreakAfter(GameObject glass, float delay) {
            if (delay > 0f)
                yield return new WaitForSeconds(delay);

            if (glass == null)
                yield break;

            SfxPlayer.Play(SfxKey.GlassBreak);
            Destroy(glass);
        }

        // 씬마다 하나 붙인다.
        public static GlassChainWatcher Install(Scene scene) {
            GameObject[] glass;
            try {
                glass = GameObject.FindGameObjectsWithTag(GlassTag);
            } catch (UnityException) {
                return null; // Glass 태그가 없는 프로젝트
            }

            var inScene = new List<GameObject>();
            foreach (var go in glass)
                if (go.scene == scene)
                    inScene.Add(go);

            if (inScene.Count < 2)
                return null;

            var host = new GameObject("[GlassChainWatcher]");
            SceneManager.MoveGameObjectToScene(host, scene);
            var watcher = host.AddComponent<GlassChainWatcher>();
            watcher.Track(inScene);
            FixDbg.Log("glass chain watching scene=" + scene.name + " cells=" + inScene.Count);
            return watcher;
        }
    }

    // 씬이 로드될 때 유리 칸을 감시하기 시작한다(스테이지1 유리 프리팹 어디서든 같은 동작).
    internal static class GlassChainInstaller {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook() {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
        }

        private static void OnLoaded(Scene scene, LoadSceneMode mode) => GlassChainWatcher.Install(scene);
    }
}
