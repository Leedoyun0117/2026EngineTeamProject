using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;

namespace LDY.CameraFollow.Editor {
    // CinemachineCamera의 Body를 CinemachineFollow → DeadZoneFollow로 바꾸고 Confiner의 감쇠를 끈다.
    // Body 단계는 컴포넌트 순서상 첫 번째 하나만 쓰이므로 CinemachineFollow는 끄지 않고 지운다.
    public static class DeadZoneFollowInstaller {
        public static string Apply(CinemachineCamera cm, CameraFollowSettings settings) {
            var go = cm.gameObject;
            var depth = -10f;
            var changes = 0;

            if (go.TryGetComponent<CinemachineFollow>(out var old)) {
                depth = old.FollowOffset.z;
                Undo.DestroyObjectImmediate(old);
                changes++;
            }

            if (!go.TryGetComponent<DeadZoneFollow>(out var follow)) {
                follow = Undo.AddComponent<DeadZoneFollow>(go);
                var so = new SerializedObject(follow);
                so.FindProperty("settings").objectReferenceValue = settings;
                so.FindProperty("depth").floatValue = depth;
                so.ApplyModifiedProperties();
                changes++;
            }
            else if (settings != null) {
                var so = new SerializedObject(follow);
                var prop = so.FindProperty("settings");
                if (prop.objectReferenceValue != settings) {
                    prop.objectReferenceValue = settings;
                    so.ApplyModifiedProperties();
                    changes++;
                }
            }

            if (go.TryGetComponent<CinemachineConfiner2D>(out var confiner) &&
                (confiner.Damping != 0f || confiner.SlowingDistance != 0f)) {
                Undo.RecordObject(confiner, "Confiner damping off");
                confiner.Damping = 0f;
                confiner.SlowingDistance = 0f;
                changes++;
            }

            return changes == 0 ? $"{go.name}: 이미 적용됨" : $"{go.name}: {changes}곳 변경 (깊이 {depth})";
        }
    }
}
