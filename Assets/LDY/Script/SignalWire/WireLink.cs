using System;
using System.Collections.Generic;
using UnityEngine;

namespace LDY.SignalWire {
    // 어댑터가 읽어 낸 연결 하나: 소스 하나와 그 소스가 작동시키는 대상들.
    public sealed class WireLink {
        public Component Source;
        public string SourceKind;

        // 대상 오브젝트(문, 묶음의 부모). 경계 상자는 안의 그림 전체로 만든다.
        public readonly List<GameObject> Targets = new List<GameObject>();

        // 오브젝트가 아닌 대상 지점(곰덫 생성 지점).
        public readonly List<Vector2> FixedPoints = new List<Vector2>();

        // 이 오브젝트들의 켜짐/꺼짐이 처음과 달라지면 소스가 작동한 것이다(문이 사라짐, 버튼이 사라짐).
        public readonly List<GameObject> Watch = new List<GameObject>();

        // 위 방식으로 알 수 없는 소스의 작동 여부(곰덫 버튼: 밟고 있는 동안 true).
        public Func<bool> Flag;

        // 수집 과정에서 일어난 일(중계 펼침, 제외)을 사람이 읽을 문장으로 남긴다(로그·점검 메뉴용).
        public readonly List<string> Notes = new List<string>();

        // 대상 경계 상자를 만들 때 빼는 오브젝트(LRDoor 안에 들어 있는 L·R 버튼).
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

        // 이 컴포넌트 타입(또는 부모 타입)의 전체 이름. 팀원 타입은 문자열로만 안다.
        string TypeFullName { get; }

        bool TryRead(Component source, WireContext context, out WireLink link, out string reason);
    }

    // 어댑터가 씬에서 찾아야 하는 것들을 한 번만 찾아 두는 곳.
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
