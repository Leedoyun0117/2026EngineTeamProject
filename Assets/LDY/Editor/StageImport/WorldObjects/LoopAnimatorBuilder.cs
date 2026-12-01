using System.IO;
using System.Text;
using LDY.FlowEditor;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace LDY.StageImportEditor {
    // 계속 도는 그림(걷기·대기)을 Animator 하나로 붙인다. 원본 스크립트가 그림 상태를 바꾸지 않을 때만 쓴다.
    // 임포터가 만든 태그 클립의 키를 복사해 LDY 폴더에 반복 클립·컨트롤러를 만든다(렌더러가 Animator와 같은 오브젝트라 경로 "").
    internal static class LoopAnimatorBuilder {
        public static bool Apply(GameObject partGo, WorldObjectCell cell, WorldPartSpec part, StringBuilder report) {
            var keys = ArtFrames.Keys(part.ArtPath, part.LoopTag, out var error);
            if (keys == null) {
                report.AppendLine($"  ✗ {part.Label}: 반복 그림을 만들지 못함 — {error}");
                return false;
            }

            FlowPaths.EnsureFolder(WorldObjectPaths.AnimationFolder);
            var stem = $"{WorldObjectPaths.AnimationFolder}/{Path.GetFileNameWithoutExtension(cell.VariantPath)}" +
                       (part.RendererPath.Length == 0 ? "" : "_" + part.RendererPath.Replace('/', '_')) + "_" + part.LoopTag;
            var clip = LoopClip(stem + ".anim", keys, ArtFrames.FrameRate(part.ArtPath, part.LoopTag));
            var controller = Controller(stem + ".controller", clip);

            var animator = partGo.GetComponent<Animator>();
            if (animator == null) animator = partGo.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            report.AppendLine($"  {part.Label}: Animator 반복 '{part.LoopTag}' {keys.Length}키, {keys[keys.Length - 1].time:0.###}초 ({stem}.controller)");
            return true;
        }

        private static AnimationClip LoopClip(string path, ObjectReferenceKeyframe[] keys, float frameRate) {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null) {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }

            clip.ClearCurves();
            clip.frameRate = frameRate;
            AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static AnimatorController Controller(string path, AnimationClip clip) {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null) return AnimatorController.CreateAnimatorControllerAtPathWithClip(path, clip);

            var machine = controller.layers[0].stateMachine;
            var state = machine.defaultState;
            if (state == null) {
                state = machine.AddState(clip.name);
                machine.defaultState = state;
            }

            state.motion = clip;
            EditorUtility.SetDirty(controller);
            return controller;
        }
    }
}
