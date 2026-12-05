using System.Collections.Generic;
using HES.Script.Object;
using LDY.StageFix;
using UnityEditor;
using UnityEngine;

namespace LDY.StageFixTools {
    // Bullet_CD 프리팹(팀원 HES/Main 소유, 소유자 허락 받음): 트리거 콜라이더, speed 12, BulletSweeper 추가.
    // YAML을 직접 고치지 않고 프리팹 편집 API로 바꾼다.
    internal static class BulletPrefabTool {
        public const string Path = "Assets/Main/02.Prefabs/Obj/Bullet_CD.prefab";
        public const float TargetSpeed = 12f;

        // 1-4 배치(씬 값)에서 읽은 낙하 거리: 대포 발사 위치 y와 위쪽 벽 바닥, 유리 윗면.
        private const float FireY = 18.08f - 0.381f * 3f;
        private const float WallBottom = 14f - 0.5f;
        private const float GlassTop = 0.5f + 0.5f;
        private const float BulletRadius = 0.125f;

        public static List<string> Run(bool apply) {
            var lines = new List<string>();
            var root = PrefabUtility.LoadPrefabContents(Path);
            try {
                var circle = root.GetComponent<CircleCollider2D>();
                var bullet = root.GetComponent<Bullet>();
                if (circle == null || bullet == null) {
                    lines.Add("중단: CircleCollider2D 또는 Bullet이 없다 (" + Path + ")");
                    return lines;
                }

                var serialized = new SerializedObject(bullet);
                var speedProp = serialized.FindProperty("speed");
                var oldSpeed = speedProp.floatValue;

                lines.Add("- CircleCollider2D.isTrigger: " + circle.isTrigger + " -> true");
                lines.Add("- Bullet.speed: " + oldSpeed + " -> " + TargetSpeed);
                lines.Add("- BulletSweeper: " + (root.GetComponent<BulletSweeper>() == null ? "추가" : "이미 있음"));
                lines.Add("- 낙하 시간(대포 발사 y=" + FireY.ToString("0.00") + ", 접촉 판정 반지름 " + BulletRadius + "):");
                lines.Add("  - 위쪽 벽에 닿기까지 " + Fall(FireY, WallBottom, oldSpeed) + " -> " + Fall(FireY, WallBottom, TargetSpeed));
                lines.Add("  - 벽이 없을 때 유리 바닥까지 " + Fall(FireY, GlassTop, oldSpeed) + " -> " + Fall(FireY, GlassTop, TargetSpeed));

                if (!apply)
                    return lines;

                circle.isTrigger = true;
                speedProp.floatValue = TargetSpeed;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                if (root.GetComponent<BulletSweeper>() == null)
                    root.AddComponent<BulletSweeper>();
                PrefabUtility.SaveAsPrefabAsset(root, Path);
                lines.Add("저장됨: " + Path);
            } finally {
                PrefabUtility.UnloadPrefabContents(root);
            }

            return lines;
        }

        private static string Fall(float fromY, float toY, float speed) {
            var distance = fromY - toY - BulletRadius;
            return distance.ToString("0.00") + "m / " + (distance / speed).ToString("0.00") + "초";
        }
    }
}
