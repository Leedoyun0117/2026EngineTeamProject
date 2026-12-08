using System;
using System.Collections.Generic;
using System.Linq;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEngine;

namespace LDY.StageImportEditor {
    // HorizontalLockSwitch마다 회전 발판(RotateBlock) 연결. 이미 연결된 건 유지
    // 규칙은 LockSwitchLinkRules(1-5는 발판 위치 고정). door(신호 블록) 연결은 SignalGroupLinker 담당
    internal sealed class LockSwitchLinkStep : ISceneStep {
        private const string SwitchType = "LDY.LockSwitch.HorizontalLockSwitch";
        private const string PlatformType = "JJB.Script.RotateBlock";

        public void Apply(SceneContext context) {
            var switches = new List<MonoBehaviour>();
            var platforms = new List<MonoBehaviour>();
            foreach (var root in context.Scene.GetRootGameObjects())
            foreach (var b in root.GetComponentsInChildren<MonoBehaviour>(true)) {
                if (b == null) continue;
                var name = b.GetType().FullName;
                if (name == SwitchType) switches.Add(b);
                else if (name == PlatformType) platforms.Add(b);
            }

            if (switches.Count == 0) return;
            var spots = platforms.Select((p, i) => new PlatformSpot(i, p.transform.position.x, p.transform.position.y)).ToList();
            foreach (var sw in switches) {
                var so = new SerializedObject(sw);
                var property = so.FindProperty("platform");
                if (property == null) continue;
                if (property.objectReferenceValue != null) {
                    context.Log.Info($"{sw.name}: 발판 이미 연결됨({property.objectReferenceValue.name})");
                    continue;
                }

                var pos = sw.transform.position;
                var index = LockSwitchLinkRules.Choose(context.Job.Assignment.StageId, pos.x, pos.y, spots, out var reason);
                if (index < 0) {
                    context.Log.Warn($"{sw.name}: 회전 발판을 못 연결함 — {reason}");
                    continue;
                }

                property.objectReferenceValue = platforms[index].transform;
                so.ApplyModifiedPropertiesWithoutUndo();
                context.Log.Info($"{sw.name}: 회전 발판 {platforms[index].name} 연결({reason})");
            }
        }
    }
}
