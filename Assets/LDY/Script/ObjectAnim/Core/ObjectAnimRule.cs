namespace LDY.ObjectAnim {
    public enum ObjectAnimKind {
        PressLatch, // 한 번 밟으면 계속 눌린 채(NormalButton)
        PressHold,  // 밟는 동안만 눌림(LongPressButton, ButtonBox)
        Visibility, // 오브젝트가 꺼지고 켜질 때 사라짐/나타남(신호 블록, LRDoor)
        Toggle      // 밟을 때마다 off/on이 바뀜(레버)
    }

    public readonly struct ClipSpec {
        public ClipSpec(string name, bool loop = false) {
            Name = name;
            Loop = loop;
        }

        public string Name { get; }
        public bool Loop { get; }
        public bool IsEmpty => string.IsNullOrEmpty(Name);
    }

    // 오브젝트 한 종류의 연결 규칙. ComponentType은 팀원 컴포넌트의 타입 이름(문자열, 어셈블리 참조 없음), null이면 그림만으로 찾는다.
    public sealed class ObjectAnimRule {
        public ObjectAnimRule(string id, string componentType, string artId, ObjectAnimKind kind, string triggerTag,
            ClipSpec idle, ClipSpec pressed, ClipSpec appear, ClipSpec disappear) {
            Id = id;
            ComponentType = componentType;
            ArtId = artId;
            Kind = kind;
            TriggerTag = triggerTag;
            Idle = idle;
            Pressed = pressed;
            Appear = appear;
            Disappear = disappear;
        }

        public string Id { get; }
        public string ComponentType { get; }
        public string ArtId { get; }
        public ObjectAnimKind Kind { get; }
        public string TriggerTag { get; }

        // 눌림 종류: Idle(평소), Pressed(눌렸을 때). 사라짐 종류: Idle(켜진 모습 "on").
        public ClipSpec Idle { get; }
        public ClipSpec Pressed { get; }
        public ClipSpec Appear { get; }
        public ClipSpec Disappear { get; }

        public bool IsPress => Kind == ObjectAnimKind.PressLatch || Kind == ObjectAnimKind.PressHold;
        public bool IsToggle => Kind == ObjectAnimKind.Toggle;

        // 토글 종류: Idle = 꺼진(off) 모습, Pressed = 켜진(on) 모습.
        public ClipSpec ToggleClip(bool isOn) => isOn ? Pressed : Idle;

        // 이 규칙이 라이브러리에 필요로 하는 클립 이름(빈 이름 제외).
        public System.Collections.Generic.IEnumerable<string> ClipNames() {
            foreach (var spec in new[] { Idle, Pressed, Appear, Disappear })
                if (!spec.IsEmpty)
                    yield return spec.Name;
        }
    }
}
