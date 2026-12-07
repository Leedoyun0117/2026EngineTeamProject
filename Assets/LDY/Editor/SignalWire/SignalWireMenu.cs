using System.Text;
using LDY.SignalWire;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LDY.SignalWireEditor {
    internal static class SignalWireMenu {
        // 읽기 전용(씬 수정 없음). 스테이지 id는 카탈로그 씬 경로로 조회
        [MenuItem("LDY/SignalWire/Log Links In Open Scene", priority = 0)]
        private static void LogLinks() {
            var scene = EditorSceneManager.GetActiveScene();
            var inventory = WireInventory.Scan(scene, WireStageId.Resolve(scene));
            var sb = new StringBuilder();
            sb.AppendLine($"[WireDbg] {scene.name} (스테이지 {inventory.StageId ?? "?"}): 소스 {inventory.SourcesSeen}개, 중계 {inventory.RelayCount}개, 연결 {inventory.Links.Count}개, 제외 {inventory.Excluded.Count}개, 건너뜀 {inventory.Skipped.Count}개");
            foreach (var link in inventory.Links) sb.AppendLine("  연결: " + link.Describe());
            foreach (var s in inventory.Excluded) sb.AppendLine("  제외: " + s);
            foreach (var s in inventory.Skipped) sb.AppendLine("  건너뜀: " + s);
            Debug.Log(sb.ToString());
        }

    }
}
