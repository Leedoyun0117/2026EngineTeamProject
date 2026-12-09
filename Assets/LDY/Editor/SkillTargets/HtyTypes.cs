using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LDY.SkillTargets.Core;
using UnityEditor;
using UnityEngine;

namespace LDY.SkillTargetsEditor {
    // Assembly-CSharp 소속이라 asmdef에서 직접 참조 불가 → 이름으로 조회
    internal static class HtyTypes {
        private static Dictionary<string, Type> _byName;

        public static Type Find(string typeName) {
            _byName ??= TypeCache.GetTypesDerivedFrom<Component>()
                .GroupBy(t => t.Name).ToDictionary(g => g.Key, g => g.First());
            return _byName.TryGetValue(typeName, out var type) ? type : null;
        }

        public static bool HasMyCanField() {
            var type = Find(HtyContract.ObjectType);
            return type != null && type.GetField(HtyContract.MyCanField,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) != null;
        }

        // 적용 전 차단 대상. MyCan 필드 없는 옛 Object_HTY에 붙이면 나중에 기본값(CanCut)으로 바뀌어 버림
        public static List<string> BlockingProblems(IEnumerable<MergedTarget> targets) {
            var problems = new List<string>();
            if (!HasMyCanField())
                problems.Add("Object_HTY에 _myCan 필드가 없음. HTY 최신 코드(origin/HTY a2a7a98: CanIf enum)를 받은 뒤 실행.");

            var missing = targets.SelectMany(t => t.Components.Select(c => c.TypeName))
                .Distinct().Where(n => Find(n) == null);
            problems.AddRange(missing.Select(n => $"컴포넌트 타입 '{n}' 을 찾을 수 없음"));
            return problems;
        }
    }
}
