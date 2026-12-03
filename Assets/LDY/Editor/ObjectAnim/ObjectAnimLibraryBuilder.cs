using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using LDY.ObjectAnim;
using LDY.Script;
using UnityEditor;
using UnityEngine;

namespace LDY.ObjectAnimEditor {
    // ObjectAnimArt 표의 그림 파일에서 프레임과 태그 구간을 읽어 Resources의 ObjectClipLibrary 에셋에 굽는다.
    // 거부(에셋에 넣지 않음): 파일 프레임 수가 표와 다름 / 빈 프레임 표기가 실제와 다름 / 규칙이 쓰는 태그가 없거나 범위를 벗어남 /
    //                       PPU가 40이 아님 / 피벗 픽셀 위치가 프레임마다 어긋남.
    // 경고만(연결함): 프레임 사각형 크기가 다름.
    public static class ObjectAnimLibraryBuilder {
        public const string AssetPath = "Assets/LDY/Resources/" + ObjectClipLibrary.ResourcePath + ".asset";

        private static readonly Regex FrameName = new Regex(@"^Frame_(\d+)$");

        [MenuItem("LDY/ObjectAnim/Build Library")]
        public static void Build() {
            var built = new List<ObjectClipLibrary.ArtData>();
            var rejected = new List<string>();

            foreach (var art in ObjectAnimArt.All) {
                if (TryBuildArt(art, out var data, out var errors, out var warnings)) {
                    built.Add(data);
                    foreach (var w in warnings)
                        Debug.LogWarning($"[ObjectAnim] {art.Id}: {w}");
                }
                else {
                    rejected.Add($"{art.Id} ({art.Path})\n  - {string.Join("\n  - ", errors)}");
                }
            }

            var library = AssetDatabase.LoadAssetAtPath<ObjectClipLibrary>(AssetPath);
            if (library == null) {
                Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));
                library = ScriptableObject.CreateInstance<ObjectClipLibrary>();
                AssetDatabase.CreateAsset(library, AssetPath);
            }

            library.arts = built.ToArray();
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();

            Debug.Log($"[ObjectAnim] {AssetPath} 갱신: 그림 {built.Count}/{ObjectAnimArt.All.Count}개 ({string.Join(", ", built.Select(b => b.artId))})");
            if (rejected.Count > 0)
                Debug.LogError("[ObjectAnim] 아래 그림은 넣지 않았다(연결되지 않음)\n" + string.Join("\n", rejected));
            Debug.Log("[ObjectAnim] 이번에 연결하지 않는 것\n- " + string.Join("\n- ", ObjectAnimRules.Unconnected));
        }

        private static bool TryBuildArt(ObjectAnimArt art, out ObjectClipLibrary.ArtData data, out List<string> errors,
            out List<string> warnings) {
            data = null;
            errors = new List<string>();
            warnings = new List<string>();

            if (!File.Exists(art.Path)) {
                errors.Add("파일이 없음");
                return false;
            }

            var bytes = File.ReadAllBytes(art.Path);
            if (!AsepriteTagParser.TryParse(bytes, out var info, out var parseError)) {
                errors.Add("태그를 읽지 못함: " + parseError);
                return false;
            }

            if (info.FrameCount != art.FrameCount) {
                errors.Add($"파일 프레임 수 {info.FrameCount}가 규칙 표({art.FrameCount})와 다름. 그림이 바뀌었으면 ObjectAnimArt를 고치세요");
                return false;
            }

            if (!CheckBlankFrames(art, bytes, errors)) return false;

            var frames = CollectFrames(art, info.FrameCount, errors);
            if (frames == null) return false;

            var present = Enumerable.Range(0, frames.Length).Where(i => frames[i] != null).ToList();
            var report = ArtShapeCheck.Validate(present.Select(i => ShapeOf(frames[i])).ToList(), ObjectAnimArt.ProjectPpu, present);
            errors.AddRange(report.Errors);
            warnings.AddRange(report.Warnings);

            var needed = ObjectAnimRules.All.Where(r => r.ArtId == art.Id).SelectMany(r => r.ClipNames()).Distinct().ToList();
            var clips = new List<ObjectClipLibrary.ClipData>();
            foreach (var name in needed) {
                var found = false;
                foreach (var tag in info.Tags) {
                    if (tag.Name != name) continue;
                    found = true;
                    if (tag.From < 0 || tag.To < tag.From || tag.To >= info.FrameCount) {
                        errors.Add($"태그 '{name}' 범위 [{tag.From}-{tag.To}]가 프레임 수 {info.FrameCount} 밖임");
                        break;
                    }

                    var seconds = new float[tag.Length];
                    for (var i = 0; i < seconds.Length; i++)
                        seconds[i] = info.DurationsMs[tag.From + i] / 1000f;
                    clips.Add(new ObjectClipLibrary.ClipData { name = name, first = tag.From, last = tag.To, seconds = seconds });
                    break;
                }

                if (!found) errors.Add($"태그 '{name}'가 없음");
            }

            if (errors.Count > 0) return false;
            data = new ObjectClipLibrary.ArtData { artId = art.Id, frames = frames, clips = clips.ToArray() };
            return true;
        }

        // 표의 BlankFrames가 파일에서 실제로 투명한 프레임과 같은지(임포터가 스프라이트를 만들지 않는 프레임).
        private static bool CheckBlankFrames(ObjectAnimArt art, byte[] bytes, List<string> errors) {
            if (!AsepriteBlankScan.TryFindBlankFrames(bytes, out var actual, out var error)) {
                errors.Add("빈 프레임을 확인하지 못함: " + error);
                return false;
            }

            if (actual.OrderBy(i => i).SequenceEqual(art.BlankFrames.OrderBy(i => i))) return true;
            errors.Add($"빈 프레임이 표({string.Join(",", art.BlankFrames)})와 파일({string.Join(",", actual)})이 다름");
            return false;
        }

        private static Sprite[] CollectFrames(ObjectAnimArt art, int frameCount, List<string> errors) {
            var frames = new Sprite[frameCount];
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(art.Path)) {
                if (!(asset is Sprite sprite)) continue;
                var match = FrameName.Match(sprite.name);
                if (!match.Success) {
                    errors.Add("예상하지 못한 스프라이트 이름: " + sprite.name);
                    continue;
                }

                var index = int.Parse(match.Groups[1].Value);
                if (index >= frameCount) errors.Add("프레임 번호가 범위를 벗어남: " + sprite.name);
                else if (frames[index] != null) errors.Add("프레임 번호 중복: " + sprite.name);
                else frames[index] = sprite;
            }

            for (var i = 0; i < frameCount; i++) {
                var blank = art.IsBlank(i);
                if (frames[i] == null && !blank) errors.Add($"Frame_{i} 가 없음");
                if (frames[i] != null && blank) errors.Add($"Frame_{i}를 빈 프레임으로 적었는데 스프라이트가 있음");
            }

            return errors.Count == 0 ? frames : null;
        }

        private static SpriteShape ShapeOf(Sprite sprite) {
            var rect = sprite.rect;
            return new SpriteShape(rect.width, rect.height, sprite.pivot.x / rect.width, sprite.pivot.y / rect.height,
                sprite.pixelsPerUnit);
        }
    }
}
