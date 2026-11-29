using System;
using System.Collections.Generic;

namespace LDY.ObjectsCore {
    public enum ArtAction {
        ModifyOriginal,
        CreateVariant,
        Skip
    }

    public enum SkipReason {
        None,
        NoTargetSprite,
        NoRenderer,
        AlreadyBound,
        HumanChanged,
        PpuNotCell,
        VariantExists
    }

    public enum CurrentSprite {
        Missing,
        DefaultSquare,
        Other,
        SameAsTarget
    }

    public readonly struct ArtBindingInput {
        public readonly string PrefabPath;
        public readonly bool HasRenderer;
        public readonly bool HasTargetSprite;
        public readonly CurrentSprite Current;
        public readonly float TargetPpu;
        public readonly bool OwnerApproved;
        public readonly bool VariantExists;

        public ArtBindingInput(string prefabPath, bool hasRenderer, bool hasTargetSprite, CurrentSprite current,
            float targetPpu, bool ownerApproved, bool variantExists) {
            PrefabPath = prefabPath;
            HasRenderer = hasRenderer;
            HasTargetSprite = hasTargetSprite;
            Current = current;
            TargetPpu = targetPpu;
            OwnerApproved = ownerApproved;
            VariantExists = variantExists;
        }
    }

    public readonly struct ArtBindingDecision {
        public readonly ArtAction Action;
        public readonly SkipReason Reason;

        public ArtBindingDecision(ArtAction action, SkipReason reason) {
            Action = action;
            Reason = reason;
        }

        public static ArtBindingDecision Skip(SkipReason reason) => new ArtBindingDecision(ArtAction.Skip, reason);
    }

    // 프리팹 하나를 원본 수정 / Variant 생성 / 건너뜀 중 무엇으로 처리할지 정하는 순수 규칙. 에셋을 읽지 않는다.
    public static class ArtBindingPlanner {
        public const string LdyOwner = "LDY";
        public const float CellPpu = 40f;
        public const string VariantFolder = "Assets/LDY/Prefab/Variants";
        public const string VariantSuffix = "_LDY";

        public static string OwnerOf(string assetPath) {
            if (string.IsNullOrEmpty(assetPath)) return "-";
            if (!assetPath.StartsWith("Assets/", StringComparison.Ordinal)) return "Package";
            var parts = assetPath.Split('/');
            return parts.Length > 2 ? parts[1] : "Assets";
        }

        public static bool IsLdy(string assetPath) => OwnerOf(assetPath) == LdyOwner;

        public static string VariantPath(string originalPath) {
            var file = originalPath.Substring(originalPath.LastIndexOf('/') + 1);
            var name = file.EndsWith(".prefab", StringComparison.Ordinal) ? file.Substring(0, file.Length - ".prefab".Length) : file;
            return $"{VariantFolder}/{name}{VariantSuffix}.prefab";
        }

        public static ArtBindingDecision Decide(ArtBindingInput input) {
            if (!input.HasTargetSprite) return ArtBindingDecision.Skip(SkipReason.NoTargetSprite);
            if (!input.HasRenderer) return ArtBindingDecision.Skip(SkipReason.NoRenderer);
            if (input.Current == CurrentSprite.SameAsTarget) return ArtBindingDecision.Skip(SkipReason.AlreadyBound);
            if (input.Current == CurrentSprite.Other) return ArtBindingDecision.Skip(SkipReason.HumanChanged);
            if (Math.Abs(input.TargetPpu - CellPpu) > 0.01f) return ArtBindingDecision.Skip(SkipReason.PpuNotCell);
            if (IsLdy(input.PrefabPath) || input.OwnerApproved) return new ArtBindingDecision(ArtAction.ModifyOriginal, SkipReason.None);
            if (input.VariantExists) return ArtBindingDecision.Skip(SkipReason.VariantExists);
            return new ArtBindingDecision(ArtAction.CreateVariant, SkipReason.None);
        }

        // 원래 콜라이더가 (바뀌기 전) 스프라이트와 같은 크기였을 때만 새 스프라이트에 맞춘다.
        public static bool ShouldFitCollider(bool fitRequested, float colliderW, float colliderH, float oldSpriteW, float oldSpriteH) {
            if (!fitRequested) return false;
            return Near(colliderW, oldSpriteW) && Near(colliderH, oldSpriteH);
        }

        // 씬 인스턴스를 바꿀 대상 프리팹. 원본에서 Variant로 가는 표에 있을 때만 돌려준다.
        public static string RebindTarget(string instanceSourcePath, IReadOnlyDictionary<string, string> originalToVariant, bool isLdyScene) {
            if (!isLdyScene || string.IsNullOrEmpty(instanceSourcePath)) return null;
            return originalToVariant.TryGetValue(instanceSourcePath, out var variant) ? variant : null;
        }

        private static bool Near(float a, float b) => Math.Abs(a - b) <= 0.01f;
    }
}
