using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace LDY.SignalWire {
    // 팀원 컴포넌트를 읽기만 하는 리플렉션 도우미. 어셈블리 참조 없이 필드·속성 이름으로 읽는다.
    internal static class ReflectField {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        // 타입 또는 부모 타입 중 전체 이름이 같은 것이 있는가.
        public static bool IsType(Type type, string fullName) {
            for (var t = type; t != null; t = t.BaseType)
                if (t.FullName == fullName)
                    return true;
            return false;
        }

        public static bool TryGetField(object owner, string name, out object value) {
            value = null;
            if (owner == null) return false;
            for (var t = owner.GetType(); t != null; t = t.BaseType) {
                var field = t.GetField(name, Flags | BindingFlags.DeclaredOnly);
                if (field == null) continue;
                value = field.GetValue(owner);
                return true;
            }

            return false;
        }

        public static bool TryGetMember(object owner, string name, out object value) {
            if (TryGetField(owner, name, out value)) return true;
            value = null;
            if (owner == null) return false;
            for (var t = owner.GetType(); t != null; t = t.BaseType) {
                var property = t.GetProperty(name, Flags | BindingFlags.DeclaredOnly);
                if (property == null || !property.CanRead) continue;
                value = property.GetValue(owner);
                return true;
            }

            return false;
        }

        // 필드 값이 GameObject, 컴포넌트, 또는 그 목록이면 GameObject 목록으로 바꾼다. 비었거나 파괴된 것은 뺀다.
        public static List<GameObject> ToObjects(object value) {
            var result = new List<GameObject>();
            Add(result, value);
            return result;
        }

        private static void Add(List<GameObject> result, object value) {
            if (value == null) return;
            if (value is GameObject go) {
                if (go != null && !result.Contains(go)) result.Add(go);
                return;
            }

            if (value is Component c) {
                if (c != null && !result.Contains(c.gameObject)) result.Add(c.gameObject);
                return;
            }

            if (value is string || !(value is IEnumerable list)) return;
            foreach (var item in list) Add(result, item);
        }
    }
}
