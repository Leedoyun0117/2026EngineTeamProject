namespace LDY.ObjectAnim {
    public enum ObjectAnimKind {
        PressLatch, // 한 번 밟으면 계속 눌림(NormalButton)
        PressHold, // 밟는 동안만 눌림(LongPressButton, ButtonBox)
        Visibility, // SetActive on/off 시 사라짐/나타남(신호 블록, LRDoor)
        Toggle, // 밟을 때마다 off/on(레버)
        Pulse, // 상태 없이 닿을 때마다 on 잠깐 → off(HES For2_2·For2_1 Switch)
        Phase // 꺼짐/점등/눌림을 컴포넌트가 결정(LDY 1-5 LockSwitch). Idle=off, Appear=lit(반복), Pressed=pressed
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

    // ComponentType은 팀원 컴포넌트 타입 이름 문자열(어셈블리 참조 없음), null이면 그림만으로 매칭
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

        // 눌림 종류: Idle(평소), Pressed(눌림). 사라짐 종류: Idle(켜진 모습 "on")
        public ClipSpec Idle { get; }
        public ClipSpec Pressed { get; }
        public ClipSpec Appear { get; }
        public ClipSpec Disappear { get; }

        // on 표시 시간(초)
        public float PulseSeconds { get; }

        // 팀원 버튼 코드에 SFX 호출이 없어서 드라이버가 대신 내야 하는 경우(HTY NormalBtnofCanon_HTY)
        public bool PlaysPressSfx { get; }

        public bool IsPress => Kind == ObjectAnimKind.PressLatch || Kind == ObjectAnimKind.PressHold;
        public bool IsToggle => Kind == ObjectAnimKind.Toggle;
        public bool IsPulse => Kind == ObjectAnimKind.Pulse;
        public bool IsPhase => Kind == ObjectAnimKind.Phase;

        // Idle = off, Pressed = on
        public ClipSpec ToggleClip(bool isOn) => isOn ? Pressed : Idle;

        // 빈 이름 제외
        public System.Collections.Generic.IEnumerable<string> ClipNames() {
            foreach (var spec in new[] { Idle, Pressed, Appear, Disappear })
                if (!spec.IsEmpty)
                    yield return spec.Name;
        }
    }
}
