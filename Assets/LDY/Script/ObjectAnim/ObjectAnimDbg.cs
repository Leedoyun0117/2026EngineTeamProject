using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace LDY.ObjectAnim {
    // 버튼 그림 연결 진단 로그 [ObjAnimDbg]. 에디터·개발 빌드에서만 호출이 남는다(릴리스에서는 호출째 사라짐).
    //  - 씬마다 한 번: 버튼별 "이름(타입) → 규칙 연결 O/X, 스프라이트 null 수"
    //  - 밟힘/뗌마다 한 줄(PressSpriteDriver)
    internal static class ObjectAnimDbg {
        private const string Tag = "[ObjAnimDbg]";

        private sealed class Entry {
            public Component Button;
            public string Type;
            public string RuleId;
            public string Reason;
            public int NullFrames;
            public int TotalFrames;
        }

        private static readonly List<Entry> Pending = new List<Entry>();
        private static readonly HashSet<int> ReportedScenes = new HashSet<int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() {
            Pending.Clear();
            ReportedScenes.Clear();
        }

        // 설치 루프에서 컴포넌트마다 부른다. 버튼 종류만 기록하고, 연결 여부는 Flush에서 드라이버 유무로 확정한다.
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Inspect(MonoBehaviour behaviour, ObjectClipLibrary library) {
            if (behaviour == null || ReportedScenes.Contains(behaviour.gameObject.scene.handle)) return;
            var type = behaviour.GetType();
            if (!IsButton(type)) return;

            var entry = new Entry { Button = behaviour, Type = type.FullName };
            Pending.Add(entry);

            if (!behaviour.TryGetComponent<SpriteRenderer>(out var sr)) {
                entry.Reason = "SpriteRenderer 없음";
                return;
            }

            if (sr.sprite == null) {
                entry.Reason = "렌더러 스프라이트가 비어 있음(None/Missing)";
                return;
            }

            if (!library.TryFind(sr.sprite, out var art)) {
                entry.Reason = $"스프라이트 '{sr.sprite.name}'가 라이브러리 그림에 없음";
                return;
            }

            entry.TotalFrames = art.frames.Length;
            foreach (var frame in art.frames)
                if (frame == null)
                    entry.NullFrames++;

            if (!ObjectAnimRules.TryMatch(type.FullName, art.artId, out var rule) &&
                !ObjectAnimRules.TryMatch(type.Name, art.artId, out rule)) {
                entry.Reason = $"규칙 없음({type.Name} + {art.artId})";
                return;
            }

            entry.RuleId = rule.Id;
            if (rule.IsPress && (!library.TryGetClip(art, rule.Idle, out _) || !library.TryGetClip(art, rule.Pressed, out _)))
                entry.Reason = $"클립 없음/프레임 null({art.artId}: {rule.Idle.Name}, {rule.Pressed.Name})";
        }

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Flush(Scene scene) {
            if (!ReportedScenes.Add(scene.handle)) {
                Pending.Clear();
                return;
            }

            if (Pending.Count == 0) {
                Debug.Log($"{Tag} {scene.name}: 버튼 없음");
                return;
            }

            foreach (var e in Pending) {
                if (e.Button == null) continue;
                var go = e.Button.gameObject;
                var attached = go.TryGetComponent<PressSpriteDriver>(out _);
                var nulls = e.TotalFrames > 0 ? $"스프라이트 null {e.NullFrames}/{e.TotalFrames}" : "스프라이트 null -";
                var line = attached
                    ? $"{Tag} {scene.name}: {go.name} ({e.Type}) → 규칙 연결 O({e.RuleId}), {nulls}"
                    : $"{Tag} {scene.name}: {go.name} ({e.Type}) → 규칙 연결 X({e.Reason ?? "드라이버가 붙지 않음"}), {nulls}";
                if (attached && e.NullFrames == 0) Debug.Log(line, go);
                else Debug.LogWarning(line, go);
            }

            Pending.Clear();
        }

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void LogEdge(Component button, ObjectAnimRule rule, string what, Collider2D other, PressEdge edge) {
            var shown = edge == PressEdge.Pressed ? "눌림 그림" : edge == PressEdge.Released ? "평소 그림" : "그림 그대로";
            var sfx = rule.PlaysPressSfx ? ", 버튼 소리(LDY 대신)" : "";
            Debug.Log($"{Tag} {button.name} {what} ← {(other != null ? other.name : "-")} → {shown}({rule.Id}){sfx}", button);
        }

        // HES ButtonParent 계열(LButton·RButton·NormalButton·LongPressButton·AlwaysButton·NormalBtnofCanon_HTY 등)과 눌림 규칙이 있는 LDY 버튼.
        private static bool IsButton(System.Type type) {
            for (var t = type.BaseType; t != null; t = t.BaseType)
                if (t.Name == "ButtonParent")
                    return true;

            foreach (var rule in ObjectAnimRules.All)
                if (rule.IsPress && (rule.ComponentType == type.FullName || rule.ComponentType == type.Name))
                    return true;

            return false;
        }
    }
}
