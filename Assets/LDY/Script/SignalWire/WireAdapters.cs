using System.Collections.Generic;
using UnityEngine;

namespace LDY.SignalWire {
    // 소스 종류별 어댑터. 하나는 한 종류의 연결 표현만 읽는다. 팀원 타입은 전체 이름 문자열로만 안다.
    public static class WireAdapters {
        public static IReadOnlyList<IWireAdapter> All { get; } = new IWireAdapter[] {
            new FieldTargetAdapter("NormalButton", WireTypeNames.NormalButton, "door"),
            new FieldTargetAdapter("CanonButton", WireTypeNames.CanonButton, "door"),
            new FieldTargetAdapter("LongPressButton", WireTypeNames.LongPressButton, "door"),
            new FieldTargetAdapter("AlwaysButton", WireTypeNames.AlwaysButton, "block"),
            new FieldTargetAdapter("Lever", WireTypeNames.Lever, "door"),
            new FieldTargetAdapter("ButtonBox", WireTypeNames.ButtonBox, "receiver"),
            new FieldTargetAdapter("BoxOnlyButton", WireTypeNames.BoxOnlyButton, "door"),
            new FieldTargetAdapter("LockSwitch", WireTypeNames.LockSwitch, "door"),
            new FieldTargetAdapter("BulletSwitch", WireTypeNames.BulletSwitch, "door"),
            new LrButtonAdapter("LButton", WireTypeNames.LButton),
            new LrButtonAdapter("RButton", WireTypeNames.RButton),
            new SemaphoreAdapter("Semaphore", WireTypeNames.Semaphore),
            new SemaphoreAdapter("LongSemaphore", WireTypeNames.LongSemaphore),
            new SpawnPointAdapter(),
        };

        public static IWireAdapter Find(System.Type type) {
            for (var t = type; t != null; t = t.BaseType)
                foreach (var adapter in All)
                    if (adapter.TypeFullName == t.FullName)
                        return adapter;
            return null;
        }
    }

    // 소스의 직렬화 필드 하나(GameObject 또는 목록)가 대상인 경우: 버튼, 레버, 상자 버튼, 락 스위치.
    // 작동 감지는 대상의 켜짐 상태 변화로 한다.
    internal sealed class FieldTargetAdapter : IWireAdapter {
        private readonly string _field;
        public string SourceKind { get; }
        public string TypeFullName { get; }

        public FieldTargetAdapter(string kind, string typeFullName, string field) {
            SourceKind = kind;
            TypeFullName = typeFullName;
            _field = field;
        }

        public bool TryRead(Component source, WireContext context, out WireLink link, out string reason) {
            link = null;
            if (!ReflectField.TryGetField(source, _field, out var value)) {
                reason = "필드 '" + _field + "'을 찾지 못함(이름이 바뀌었을 수 있음)";
                return false;
            }

            var targets = ReflectField.ToObjects(value);
            if (targets.Count == 0) {
                reason = "대상 '" + _field + "'이 비어 있음";
                return false;
            }

            link = new WireLink { Source = source, SourceKind = SourceKind };
            link.Targets.AddRange(targets);
            link.Watch.AddRange(targets);
            reason = null;
            return true;
        }
    }

    // L·R 버튼: 대상은 같은 루트의 LRDoor. 누르면 버튼 오브젝트가 꺼지므로 그것을 작동으로 본다.
    internal sealed class LrButtonAdapter : IWireAdapter {
        public string SourceKind { get; }
        public string TypeFullName { get; }

        public LrButtonAdapter(string kind, string typeFullName) {
            SourceKind = kind;
            TypeFullName = typeFullName;
        }

        public bool TryRead(Component source, WireContext context, out WireLink link, out string reason) {
            link = null;
            Component door = null;
            foreach (var b in source.transform.root.GetComponentsInChildren<MonoBehaviour>(true)) {
                if (b == null || !ReflectField.IsType(b.GetType(), WireTypeNames.LrDoor)) continue;
                door = b;
                break;
            }

            if (door == null) {
                reason = "같은 루트에서 LRDoor를 찾지 못함";
                return false;
            }

            link = new WireLink { Source = source, SourceKind = SourceKind };
            link.Targets.Add(door.gameObject);
            link.Watch.Add(source.gameObject);
            // 문 경계에서 L·R 버튼 자신은 뺀다(버튼이 문 그림 안에 들어 있어도 선이 버튼에서 시작하도록).
            foreach (var b in door.transform.GetComponentsInChildren<MonoBehaviour>(true))
                if (b != null && (ReflectField.IsType(b.GetType(), WireTypeNames.LButton) || ReflectField.IsType(b.GetType(), WireTypeNames.RButton)))
                    link.BoundsExclude.Add(b.gameObject);
            reason = null;
            return true;
        }
    }

    // Semaphore·LongSemaphore: 대상은 씬의 Receiver(싱글턴)가 든 receivers 목록(신호 묶음).
    internal sealed class SemaphoreAdapter : IWireAdapter {
        public string SourceKind { get; }
        public string TypeFullName { get; }

        public SemaphoreAdapter(string kind, string typeFullName) {
            SourceKind = kind;
            TypeFullName = typeFullName;
        }

        public bool TryRead(Component source, WireContext context, out WireLink link, out string reason) {
            link = null;
            var receiver = context.Receiver;
            if (receiver == null) {
                reason = "씬에 Receiver가 없음";
                return false;
            }

            if (!ReflectField.TryGetField(receiver, "receivers", out var value)) {
                reason = "Receiver.receivers 필드를 찾지 못함";
                return false;
            }

            var targets = ReflectField.ToObjects(value);
            if (targets.Count == 0) {
                reason = "Receiver.receivers가 비어 있음";
                return false;
            }

            link = new WireLink { Source = source, SourceKind = SourceKind };
            link.Targets.AddRange(targets);
            link.Watch.AddRange(targets);
            reason = null;
            return true;
        }
    }

    // 곰덫 생성 버튼: 대상은 곰덫이 만들어질 지점(SpawnPosition). 밟고 있는 동안(IsPressed)을 작동으로 본다.
    internal sealed class SpawnPointAdapter : IWireAdapter {
        public string SourceKind => "TrapSpawnButton";
        public string TypeFullName => WireTypeNames.TrapSpawnButton;

        public bool TryRead(Component source, WireContext context, out WireLink link, out string reason) {
            link = null;
            if (!ReflectField.TryGetMember(source, "SpawnPosition", out var value) || !(value is Vector2 point)) {
                reason = "SpawnPosition 속성을 읽지 못함";
                return false;
            }

            link = new WireLink { Source = source, SourceKind = SourceKind };
            link.FixedPoints.Add(point);
            link.Flag = () => source != null && ReflectField.TryGetMember(source, "IsPressed", out var pressed) && pressed is bool b && b;
            reason = null;
            return true;
        }
    }
}
