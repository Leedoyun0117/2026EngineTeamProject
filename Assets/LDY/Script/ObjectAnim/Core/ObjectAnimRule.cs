namespace LDY.ObjectAnim {
    public enum ObjectAnimKind {
        PressLatch, // 한 번 밟으면 계속 눌린 채(NormalButton)
        PressHold,  // 밟는 동안만 눌림(LongPressButton, ButtonBox)
        Visibility, // 오브젝트가 꺼지고 켜질 때 사라짐/나타남(신호 블록, LRDoor)
        Toggle,     // 밟을 때마다 off/on이 바뀜(레버)
        Pulse,      // 상태 없이 닿을 때마다 on 그림을 잠깐 보였다가 off로 돌아옴(HES For2_2·For2_1 Switch)
        Phase       // 꺼짐/점등/눌림 3상태를 컴포넌트가 정함(LDY 1-5 LockSwitch). Idle=off, Appear=lit(반복), Pressed=pressed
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
            ClipSpec idle, ClipSpec pressed, ClipSpec appear, ClipSpec disappear, float pulseSeconds = 0f,
            bool playsPressSfx = false) {
            Id = id;
            ComponentType = componentType;
            ArtId = artId;
            Kind = kind;
            TriggerTag = triggerTag;
            Idle = idle;
            Pressed = pressed;
            Appear = appear;
            Disappear = disappear;
            PulseSeconds = pulseSeconds > 0f ? pulseSeconds : 0.3f;
            PlaysPressSfx = playsPressSfx;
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

        // Pulse 종류: on 그림을 보이는 시간(초).
        public float PulseSeconds { get; }

        // 눌림 종류: 팀원 버튼 코드에 효과음 호출이 없어 드라이버가 대신 버튼 소리를 내야 하는가(HTY NormalBtnofCanon_HTY).
        public bool PlaysPressSfx { get; }

        public bool IsPress => Kind == ObjectAnimKind.PressLatch || Kind == ObjectAnimKind.PressHold;
        public bool IsToggle => Kind == ObjectAnimKind.Toggle;
        public bool IsPulse => Kind == ObjectAnimKind.Pulse;
        public bool IsPhase => Kind == ObjectAnimKind.Phase;

        // 토글·펄스 종류: Idle = 꺼진(off) 모습, Pressed = 켜진(on) 모습.
        public ClipSpec ToggleClip(bool isOn) => isOn ? Pressed : Idle;

        // 이 규칙이 라이브러리에 필요로 하는 클립 이름(빈 이름 제외).
        public System.Collections.Generic.IEnumerable<string> ClipNames() {
            foreach (var spec in new[] { Idle, Pressed, Appear, Disappear })
                if (!spec.IsEmpty)
                    yield return spec.Name;
        }
    }
}
