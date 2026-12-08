using System;
using System.Collections.Generic;
using System.Linq;

namespace LDY.TitlePlayer.Core {
    // PlayerInput(JJB 소유 JJBInput 에셋)에서 이름으로 찾는 맵·액션
    // 팀원이 이름 바꾸면 여기만 수정. LDY/Merge/Validate Open Stage가 이 목록으로 에셋 검사
    public static class InputActionNames {
        public const string Map = "Player";
        public const string Move = "Move";
        public const string Jump = "Jump";
        public const string Interact = "Interact";

        public static readonly IReadOnlyList<string> Required = new[] { Move, Jump, Interact };

        public static string MissingMessage(string assetName, string action) =>
            $"{assetName}에 '{action}' 액션 없음 – 타이틀 입력 비활성";

        // required 순서대로 반환
        public static List<string> Missing(IEnumerable<string> available, IEnumerable<string> required) {
            var present = new HashSet<string>(available ?? Enumerable.Empty<string>(), StringComparer.Ordinal);
            return (required ?? Enumerable.Empty<string>()).Where(name => !present.Contains(name)).ToList();
        }
    }

    // 못 찾으면 onMissing 1회 호출 후 재탐색 없이 null(그 기능만 꺼짐)
    public sealed class OptionalLookup<T> where T : class {
        private readonly Func<string, T> _find;
        private readonly Action<string> _onMissing;
        private bool _resolved;
        private T _value;

        public OptionalLookup(string name, Func<string, T> find, Action<string> onMissing) {
            Name = name;
            _find = find;
            _onMissing = onMissing;
        }

        public string Name { get; }

        public T Get() {
            if (_resolved) return _value;
            _resolved = true;
            _value = _find?.Invoke(Name);
            if (_value == null) _onMissing?.Invoke(Name);
            return _value;
        }
    }

    // 여러 입력 객체가 같은 액션을 찾아도 로그 1회
    public sealed class MissingReport {
        private readonly HashSet<string> _reported = new HashSet<string>(StringComparer.Ordinal);

        public bool TryMark(string key) => _reported.Add(key ?? "");
    }
}
