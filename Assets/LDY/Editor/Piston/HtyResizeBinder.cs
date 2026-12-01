using System;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace LDY.PistonEditor {
    // HTY 컴포넌트는 Assembly-CSharp에 있어 asmdef에서 직접 참조할 수 없다. 이름으로 찾아 붙이기만 하고 HTY 코드는 고치지 않는다.
    // TargetSelector_HTY가 콜라이더의 transform에서 SpriteRenderer·ReScaleObject_HTY를 찾으므로 모두 머리 한 오브젝트에 둔다.
    internal static class HtyResizeBinder {
        private const string ObjectType = "Object_HTY";
        private const string ReScaleType = "ReScaleObject_HTY";
        private const string MyCanField = "_myCan";
        private const string CanResize = "CanResize";

        public static bool Apply(GameObject head, StringBuilder report) {
            var objectType = Find(ObjectType);
            var reScaleType = Find(ReScaleType);
            if (objectType == null || reScaleType == null) {
                report.AppendLine($"중단: HTY 타입을 찾지 못함 ({ObjectType}: {objectType != null}, {ReScaleType}: {reScaleType != null})");
                return false;
            }

            var target = head.GetComponent(objectType);
            if (target == null) target = head.AddComponent(objectType);
            var so = new SerializedObject(target);
            var myCan = so.FindProperty(MyCanField);
            var index = myCan != null ? Array.IndexOf(myCan.enumNames, CanResize) : -1;
            if (index < 0) {
                report.AppendLine($"중단: {ObjectType}.{MyCanField}에 {CanResize}가 없음");
                return false;
            }

            myCan.enumValueIndex = index;
            so.ApplyModifiedPropertiesWithoutUndo();
            if (head.GetComponent(reScaleType) == null) head.AddComponent(reScaleType);
            return true;
        }

        private static Type Find(string name) =>
            TypeCache.GetTypesDerivedFrom<Component>().FirstOrDefault(t => t.Name == name);
    }
}
