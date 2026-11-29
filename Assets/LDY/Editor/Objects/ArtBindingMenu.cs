using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LDY.ObjectsCore;
using UnityEditor;
using UnityEngine;

namespace LDY.ObjectsEditor {
    internal static class ArtBindingMenu {
        private const string Root = "LDY/Objects/";
        private const string ReportFolder = "_incoming/reports";

        private const string Stage1Art = "Assets/LDY/Sprites/stage1_music_objects/stage1_music_objects/";
        private const string Stage3Art = "Assets/LDY/Sprites/stage3_recycle_objects (1)/stage3_recycle_objects/";

        // 조사에서 "확실"로 판정한 것만. fitCollider=false는 크기 보정 중인 프리팹.
        private static readonly (string prefab, string sprite, bool fit)[] Certain = {
            ("Assets/HES/prefab/FakeBlock.prefab", Stage3Art + "fake_block.aseprite", true),
            ("Assets/HES/prefab/RealBlock.prefab", Stage3Art + "real_block.aseprite", true),
            ("Assets/HES/prefab/SwitchToInvisibleDoor.prefab", Stage1Art + "signal_block.aseprite", true),
            ("Assets/LDY/Prefabs/Stage1/Stage1_Gear.prefab", Stage1Art + "gearLow.aseprite", false)
        };

        [MenuItem(Root + "Create ArtBinding (Seed)", priority = 20)]
        private static void Seed() {
            var binding = ArtBindingRunner.Load();
            if (binding == null) {
                binding = ScriptableObject.CreateInstance<ArtBinding>();
                AssetDatabase.CreateAsset(binding, ArtBinding.AssetPath);
            }

            var added = new List<string>();
            foreach (var (prefabPath, spritePath, fit) in Certain) {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                var sprite = FirstFrame(spritePath);
                if (prefab == null || sprite == null) {
                    Debug.LogWarning($"[ArtBinding] 건너뜀(에셋 없음): {prefabPath} / {spritePath}");
                    continue;
                }

                if (binding.Entries.Any(e => e.prefab == prefab)) continue;
                binding.Entries.Add(new ArtBinding.Entry { prefab = prefab, sprite = sprite, fitCollider = fit });
                added.Add(prefabPath);
            }

            EditorUtility.SetDirty(binding);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ArtBinding] {ArtBinding.AssetPath} 시드 {added.Count}건 추가, ownerApproved는 비워 둠\n" + string.Join("\n", added));
        }

        [MenuItem(Root + "Bind Art (Dry Run)", priority = 21)]
        private static void DryRun() {
            var binding = RequireBinding();
            if (binding == null) return;
            Write(Table(ArtBindingRunner.BuildPlan(binding), "Bind Art (Dry Run)"), "art_bind_dry_run.md");
        }

        [MenuItem(Root + "Bind Art (Apply)", priority = 22)]
        private static void Apply() {
            var binding = RequireBinding();
            if (binding == null) return;

            var rows = ArtBindingRunner.BuildPlan(binding);
            var actions = rows.Count(r => r.Decision.Action != ArtAction.Skip);
            if (actions == 0) {
                Write(Table(rows, "Bind Art (Apply) - 바꿀 것 없음"), "art_bind_apply.md");
                return;
            }

            var modify = rows.Count(r => r.Decision.Action == ArtAction.ModifyOriginal);
            var variants = rows.Count(r => r.Decision.Action == ArtAction.CreateVariant);
            if (!EditorUtility.DisplayDialog("Bind Art", $"원본 수정 {modify}개, Variant 생성 {variants}개를 적용합니다.", "적용", "취소"))
                return;

            ArtBindingRunner.Apply(rows);
            Write(Table(ArtBindingRunner.BuildPlan(binding), $"Bind Art (Apply) 결과: 원본 수정 {modify}, Variant {variants} (아래는 적용 후 상태)"), "art_bind_apply.md");
        }

        // 연결 대상 텍스처 중 LDY 소유·PPU≠40인 것을 40으로 맞춘다. 같은 텍스처를 다른 프리팹·씬이 쓰면 건드리지 않는다.
        [MenuItem(Root + "Fix Art PPU For Bindings", priority = 23)]
        private static void FixPpu() {
            var binding = RequireBinding();
            if (binding == null) return;

            var textures = binding.Entries.Where(e => e.sprite != null && !Mathf.Approximately(e.sprite.pixelsPerUnit, ArtBindingPlanner.CellPpu))
                .Select(e => AssetDatabase.GetAssetPath(e.sprite)).Where(ArtBindingPlanner.IsLdy).Distinct().ToList();
            var shared = SharedTextures(textures, binding);
            var targets = textures.Except(shared).ToList();

            var sb = new StringBuilder("## Fix Art PPU For Bindings\n\n");
            sb.AppendLine("PPU 40으로 바꿀 텍스처:");
            foreach (var t in targets) sb.AppendLine("- " + t);
            sb.AppendLine("\n다른 프리팹·씬이 같이 써서 건너뛴 텍스처:");
            foreach (var t in shared) sb.AppendLine("- " + t);
            Write(sb.ToString(), "art_bind_ppu.md");

            if (targets.Count == 0 || !EditorUtility.DisplayDialog("Fix Art PPU", $"텍스처 {targets.Count}개를 PPU 40으로 바꿉니다.", "적용", "취소")) return;

            AssetDatabase.StartAssetEditing();
            try {
                foreach (var t in targets) SpritePpuMenu.Reimport(t);
            }
            finally {
                AssetDatabase.StopAssetEditing();
            }

            AssetDatabase.Refresh();
        }

        private static List<string> SharedTextures(List<string> textures, ArtBinding binding) {
            var own = new HashSet<string>(binding.Entries.Where(e => e.prefab != null).Select(e => AssetDatabase.GetAssetPath(e.prefab)));
            var shared = new HashSet<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab t:Scene t:AnimationClip", new[] { "Assets" })) {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (own.Contains(path)) continue;
                foreach (var dependency in AssetDatabase.GetDependencies(path, false))
                    if (textures.Contains(dependency)) shared.Add(dependency);
            }

            return shared.ToList();
        }

        private static ArtBinding RequireBinding() {
            var binding = ArtBindingRunner.Load();
            if (binding == null)
                Debug.LogError($"[ArtBinding] {ArtBinding.AssetPath} 없음. LDY/Objects/Create ArtBinding (Seed)를 먼저 실행하세요.");
            return binding;
        }

        private static Sprite FirstFrame(string path) {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name).ToList();
            return sprites.FirstOrDefault(s => s.name == "Frame_0") ?? sprites.FirstOrDefault();
        }

        private static string Table(List<ArtRow> rows, string title) {
            var sb = new StringBuilder($"## {title}\n\n");
            sb.AppendLine("| 처리 | 이유 | 프리팹(소유) | 스프라이트 | PPU | 현재 | 만들/쓸 Variant | CustomBlockMap 변경 |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|");
            foreach (var r in rows.OrderBy(r => r.Decision.Action).ThenBy(r => r.PrefabPath)) {
                var action = r.Decision.Action == ArtAction.ModifyOriginal ? "원본 수정"
                    : r.Decision.Action == ArtAction.CreateVariant ? "Variant 생성" : "건너뜀";
                var variant = r.Decision.Action == ArtAction.CreateVariant ? r.VariantPath : "";
                sb.AppendLine($"| {action} | {(r.Decision.Reason == SkipReason.None ? "" : Reason(r.Decision.Reason))} | {r.PrefabPath} ({r.Owner}) | " +
                              $"{r.SpritePath} | {r.Ppu} | {r.Current} | {variant} | {string.Join(", ", r.MapEntries)} |");
            }

            return sb.ToString();
        }

        private static string Reason(SkipReason reason) {
            switch (reason) {
                case SkipReason.NoTargetSprite: return "스프라이트 비어 있음";
                case SkipReason.NoRenderer: return "SpriteRenderer 없음";
                case SkipReason.AlreadyBound: return "이미 연결됨";
                case SkipReason.HumanChanged: return "사람이 바꾼 스프라이트(덮어쓰지 않음)";
                case SkipReason.PpuNotCell: return "PPU≠40 (Fix Art PPU For Bindings 먼저)";
                case SkipReason.VariantExists: return "Variant 이미 있음";
                default: return "";
            }
        }

        internal static void Write(string text, string file) {
            Directory.CreateDirectory(ReportFolder);
            File.WriteAllText(Path.Combine(ReportFolder, file), text);
            EditorGUIUtility.systemCopyBuffer = text;
            Debug.Log(text + $"\n(_incoming/reports/{file} 저장)");
        }
    }
}
