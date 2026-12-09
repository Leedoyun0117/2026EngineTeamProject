using System.Collections.Generic;

namespace LDY.Hud.Core {
    public enum HighlightMaterialKind {
        Other, // 대상 본래 머티리얼(Sprite-Lit-Default 등)
        Highlight, // HTY 외곽선 머티리얼(인스턴스 사본 포함)
        Default // HTY가 선택 해제 때 되돌리는 _originMat(인스턴스 사본 포함)
    }

    // 인스턴스 사본 때문에 객체 동일성 대신 이름(" (Instance)" 제외) + 셰이더로 판별
    public static class HighlightMaterialRules {
        private const string InstanceSuffix = " (Instance)";

        public static string BaseName(string name) {
            if (string.IsNullOrEmpty(name))
                return string.Empty;

            while (name.EndsWith(InstanceSuffix))
                name = name.Substring(0, name.Length - InstanceSuffix.Length);
            return name;
        }

        public static HighlightMaterialKind Classify(string name, string shader,
            string highlightName, string highlightShader, string originName, string originShader) {
            var baseName = BaseName(name);
            if (baseName.Length == 0)
                return HighlightMaterialKind.Other;

            if (baseName == BaseName(highlightName) ||
                (!string.IsNullOrEmpty(shader) && shader == highlightShader && shader != originShader))
                return HighlightMaterialKind.Highlight;

            if (baseName == BaseName(originName))
                return HighlightMaterialKind.Default;

            return HighlightMaterialKind.Other;
        }

        // 하이라이트 꺼진 동안엔 하이라이트·HTY가 되돌린 Default 둘 다 본래 머티리얼로 복구
        public static bool NeedsRepair(HighlightMaterialKind kind, bool hidden) =>
            hidden && kind != HighlightMaterialKind.Other;
    }

    // 하이라이트·Default가 아닌 것만 "본래"로 인정, 한 번 기록하면 덮어쓰지 않음
    public sealed class OriginalMaterialLedger<TKey, TMaterial> where TKey : class where TMaterial : class {
        private readonly Dictionary<TKey, TMaterial> _originals = new Dictionary<TKey, TMaterial>();

        public int Count => _originals.Count;

        public bool Remember(TKey key, TMaterial material, HighlightMaterialKind kind) {
            if (key == null || material == null || kind != HighlightMaterialKind.Other || _originals.ContainsKey(key))
                return false;

            _originals[key] = material;
            return true;
        }

        public bool TryGet(TKey key, out TMaterial material) {
            material = null;
            return key != null && _originals.TryGetValue(key, out material);
        }

        public void Clear() => _originals.Clear();

        public void Prune(System.Func<TKey, bool> isDead) {
            var dead = new List<TKey>();
            foreach (var key in _originals.Keys)
                if (isDead(key))
                    dead.Add(key);
            foreach (var key in dead)
                _originals.Remove(key);
        }
    }
}
