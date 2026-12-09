using System.Collections;
using System.Collections.Generic;
using LDY.Audio;
using LDY.Audio.Core;
using LDY.StageFix.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.StageFix {
    // 포탄이 유리 한 칸을 깨면(Destroy) 같은 줄로 이어진 유리 전체가
    // 가까운 칸부터 interval(기본 0.04초) 간격으로 연쇄 파괴. 이어짐 판정은 GlassChainPlanner
    // HES Bullet 수정 없이 씬마다 감시자 하나가 Glass 태그 칸을 지켜보다 사라진 칸 발견 시 연쇄 시작
    // OnDestroy를 안 써서 씬 전환·종료 파괴로는 연쇄 안 됨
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

        public static GlassChainWatcher Install(Scene scene) {
            GameObject[] glass;
            try {
                glass = GameObject.FindGameObjectsWithTag(GlassTag);
            } catch (UnityException) {
                return null; // Glass 태그 미정의 프로젝트 대비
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

    // 스테이지1 유리 프리팹 어디서든 같은 동작
    internal static class GlassChainInstaller {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook() {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
        }

        private static void OnLoaded(Scene scene, LoadSceneMode mode) => GlassChainWatcher.Install(scene);
    }
}
