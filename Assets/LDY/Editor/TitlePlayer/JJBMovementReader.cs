using LDY.PlayerMotion;
using LDY.PlayerMotion.Core;
using LDY.TitlePlayer.Core;
using UnityEditor;
using UnityEngine;

namespace LDY.Script.Editor {
    // 스테이지 플레이어 이동 값(PlayerMoveSettings)을 읽기만 한다.
    public static class JJBMovementReader {
        public static PlayerMoveSettings LoadSettings(out string source) {
            var asset = AssetDatabase.LoadAssetAtPath<PlayerMoveSettings>(PlayerMotionMenu.AssetPath);
            source = asset != null ? PlayerMotionMenu.AssetPath : "에셋 없음 → 코드 기본값";
            return asset;
        }

        public static StageMoveValues Read(PlayerMoveSettings settings) {
            var tuning = settings != null ? settings.Tuning : MotionTuning.Default;
            var launch = tuning.Launch;
            var velocity = JumpPhysics.StepCompensated(launch.Velocity, launch.Gravity, Time.fixedDeltaTime);
            return new StageMoveValues(tuning.MaxSpeed, velocity, launch.Gravity, tuning.TimeToApex);
        }
    }
}
