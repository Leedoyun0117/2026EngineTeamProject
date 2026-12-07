using System;
using System.Collections.Generic;
using UnityEngine;

namespace LDY.SignalWire {
    public sealed class WireLink {
        public Component Source;
        public string SourceKind;

        // 경계 상자는 안의 그림 전체로
        public readonly List<GameObject> Targets = new List<GameObject>();

        // 곰덫 생성 지점처럼 오브젝트 아닌 대상
        public readonly List<Vector2> FixedPoints = new List<Vector2>();

        // 켜짐/꺼짐이 처음과 달라지면 작동(문이 사라짐, 버튼이 사라짐)
        public readonly List<GameObject> Watch = new List<GameObject>();

        // 위 방식으로 못 알아내는 소스용(곰덫 버튼: 밟는 동안 true)
        public Func<bool> Flag;

        // 로그·점검 메뉴용 사람이 읽는 메모(중계 펼침, 제외)
        public readonly List<string> Notes = new List<string>();

        // LRDoor 안에 들어 있는 L·R 버튼
        public readonly List<GameObject> BoundsExclude = new List<GameObject>();

        public string Describe() {
            var names = new List<string>();
            foreach (var t in Targets)
                if (t != null)
                    names.Add(t.name);
            foreach (var p in FixedPoints) names.Add(p.ToString());
            var text = SourceKind + " '" + (Source != null ? Source.name : "?") + "' -> [" + string.Join(", ", names) + "]";
            return Notes.Count == 0 ? text : text + " {" + string.Join("; ", Notes) + "}";
        }
    }

    public interface IWireAdapter {
        string SourceKind { get; }

        // 부모 타입 포함. 팀원 타입은 문자열로만
        string TypeFullName { get; }

        bool TryRead(Component source, WireContext context, out WireLink link, out string reason);
    }

    // 씬 탐색 결과 1회 캐시
    public sealed class WireContext {
        private readonly UnityEngine.SceneManagement.Scene _scene;
        private Component _receiver;
        private bool _receiverSearched;

        public WireContext(UnityEngine.SceneManagement.Scene scene) => _scene = scene;

        public Component FindByTypeName(string fullName) {
            foreach (var b in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (b != null && b.gameObject.scene == _scene && ReflectField.IsType(b.GetType(), fullName))
                    return b;
            return null;
        }

        public Component Receiver {
            get {
                if (_receiverSearched) return _receiver;
                _receiverSearched = true;
                _receiver = FindByTypeName(WireTypeNames.Receiver);
                return _receiver;
            }
        }
    }

    public static class WireTypeNames {
        public const string NormalButton = "HES.Script.Object.NormalButton";
        public const string CanonButton = "NormalBtnofCanon_HTY";
        public const string LongPressButton = "HES.Script.Object.LongPressButton";
        public const string AlwaysButton = "JJB.Script.AlwaysButton";
        public const string Lever = "HES.Script.Object.Switch";
        public const string ButtonBox = "HES.Script.Object.ButtonBox";
        public const string LButton = "HES.Script.Object.LButton";
        public const string RButton = "HES.Script.Object.RButton";
        public const string LrDoor = "HES.Script.Object.LRDoor";
        public const string Semaphore = "HES.Script.Object.Semaphore";
        public const string LongSemaphore = "HES.Script.Object.LongSemaphore";
        public const string Receiver = "HES.Script.Object.Receiver";
        public const string Block = "HES.Script.Object.Block";
        public const string BlockManager = "HES.Script.Object.BlockManager";
        public const string BoxOnlyButton = "LDY.BoxButton.BoxOnlyButton";
        public const string LockSwitch = "LDY.LockSwitch.HorizontalLockSwitch";
        public const string TrapSpawnButton = "LDY.TrapSpawn.TrapSpawnButton";
        public const string BulletSwitch = "LDY.Cannonball.BulletSwitch";
        public const string DarkOnlyBlock = "LDY.Stage.DarkOnlyBlock";
    }
}
