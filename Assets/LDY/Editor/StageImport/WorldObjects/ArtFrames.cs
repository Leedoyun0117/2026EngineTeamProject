using System.Collections.Generic;
using System.IO;
using System.Linq;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEngine;

namespace LDY.StageImportEditor {
    // Aseprite 그림에서 프레임 고르기. 태그는 임포터가 만든 같은 이름의 AnimationClip으로 찾는다(프레임 번호로 고르지 않음:
    // 똑같은 프레임은 스프라이트 하나로 합쳐져 번호가 어긋날 수 있다).
    internal static class ArtFrames {
        private const string SpriteProperty = "m_Sprite";

        public static Sprite Still(WorldPartSpec part, out string error) {
            error = null;
            var tag = part.StillTag ?? part.LoopTag;
            if (tag != null) return ByTag(part, tag, out error);

            var sprites = AssetDatabase.LoadAllAssetRepresentationsAtPath(part.ArtPath).OfType<Sprite>().OrderBy(s => s.name).ToList();
            var name = part.SpriteName ?? Path.GetFileNameWithoutExtension(part.ArtPath);
            var sprite = sprites.FirstOrDefault(s => s.name == name) ?? (sprites.Count == 1 ? sprites[0] : null);
            if (sprite == null) error = $"스프라이트 '{name}'를 찾지 못함 ({sprites.Count}개: {string.Join(", ", sprites.Take(5).Select(s => s.name))})";
            return sprite;
        }

        // 클립이 있으면 첫 키, 없으면 StillFrameRule(정지 칸만 태그 범위 첫 프레임 스프라이트, 반복 칸은 실패).
        private static Sprite ByTag(WorldPartSpec part, string tag, out string error) {
            bool loop = part.StillTag == null;
            bool hasClip = AssetDatabase.LoadAllAssetRepresentationsAtPath(part.ArtPath).OfType<AnimationClip>().Any(c => c.name == tag);
            if (hasClip) {
                var keys = Keys(part.ArtPath, tag, out error);
                var first = keys?.Select(k => k.value as Sprite).FirstOrDefault(s => s != null);
                if (first == null && error == null) error = $"태그 '{tag}' 클립에 스프라이트 키가 없음";
                return first;
            }

            int frameCount = 0;
            List<AsepriteTag> tags = null;
            if (!loop && !AsepriteTags.TryRead(File.ReadAllBytes(part.ArtPath), out frameCount, out tags, out error)) {
                error = $"태그 '{tag}' 클립 없음, 파일 태그도 못 읽음: {error}";
                return null;
            }

            var choice = StillFrameRule.Choose(tag, loop, false, frameCount, tags, Path.GetFileNameWithoutExtension(part.ArtPath));
            if (choice.Source == StillFrameSource.Fail) { error = choice.Error; return null; }

            var sprites = AssetDatabase.LoadAllAssetRepresentationsAtPath(part.ArtPath).OfType<Sprite>().ToList();
            var sprite = sprites.FirstOrDefault(s => s.name == choice.SpriteName) ?? (frameCount == 1 && sprites.Count == 1 ? sprites[0] : null);
            error = sprite == null
                ? $"태그 '{tag}' 클립 없음 → 첫 프레임 스프라이트 '{choice.SpriteName}'를 찾지 못함 ({sprites.Count}개: {string.Join(", ", sprites.Take(5).Select(s => s.name))})"
                : null;
            return sprite;
        }

        // 태그 클립의 스프라이트 키(시간 포함). 없으면 null과 이유.
        public static ObjectReferenceKeyframe[] Keys(string artPath, string tag, out string error) {
            error = null;
            var clips = AssetDatabase.LoadAllAssetRepresentationsAtPath(artPath).OfType<AnimationClip>().ToList();
            var clip = clips.FirstOrDefault(c => c.name == tag);
            if (clip == null) {
                error = $"태그 '{tag}' 클립 없음 (있는 클립: {(clips.Count == 0 ? "없음 → 임포터의 Generate Animation Clips 확인" : string.Join(", ", clips.Select(c => c.name)))})";
                return null;
            }

            foreach (var binding in AnimationUtility.GetObjectReferenceCurveBindings(clip)) {
                if (binding.propertyName != SpriteProperty) continue;
                return AnimationUtility.GetObjectReferenceCurve(clip, binding);
            }

            error = $"태그 '{tag}' 클립에 스프라이트 곡선이 없음";
            return null;
        }

        public static float FrameRate(string artPath, string tag) {
            var clip = AssetDatabase.LoadAllAssetRepresentationsAtPath(artPath).OfType<AnimationClip>().FirstOrDefault(c => c.name == tag);
            return clip != null ? clip.frameRate : 60f;
        }
    }
}
