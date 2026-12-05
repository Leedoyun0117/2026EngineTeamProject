using System.Collections.Generic;

namespace LDY.ObjectAnim {
    // 오브젝트별 연결 설정 표(데이터). 새 오브젝트를 붙일 때는 여기 한 줄과 ObjectAnimArt 한 줄만 더한다.
    public static class ObjectAnimRules {
        // HES NormalButton·LongPressButton·Switch는 태그를 보지 않고 어떤 콜라이더가 들어와도 반응한다(ButtonParent의 Player 태그는 IsPressed에만 쓰인다).
        // 트리거 태그가 null이면 "아무 콜라이더나"라는 뜻이다.
        public const string AnyCollider = null;
        public const string PlayerTag = "Player";
        public const string BoxTag = "Box";       // HES ButtonBox가 확인하는 태그
        public const string SwitchType = "HES.Script.Object.Switch";
        // 상자 전용 버튼(LDY BoxOnlyButton): 태그가 아니라 상자 컴포넌트로 판정하므로, 드라이버가 버튼 컴포넌트에 물어보라는 표시.
        public const string BoxOnlyTrigger = "#box-only";
        public const string BoxOnlyButtonType = "LDY.BoxButton.BoxOnlyButton";
        // 2-3 곰덫 생성 버튼(LDY TrapSpawnButton): 플레이어가 올라설 때만 반응하고 월드 2 버튼과 같은 그림을 쓴다. 벌·곰덫에는 반응하지 않아야 해서 태그를 본다.
        public const string TrapSpawnButtonType = "LDY.TrapSpawn.TrapSpawnButton";
        // 2-2 포탄 스위치(LDY BulletSwitch): 레버와 같은 이름의 private bool _isActive를 읽어 off/on 그림을 바꾼다. 월드 2 레버 그림을 임시로 쓴다(과녁 그림 필요).
        public const string BulletSwitchType = "LDY.Cannonball.BulletSwitch";
        // 상태 없는 이벤트형 레버: 플레이어가 닿을 때마다 한 번 동작한다(2-2 대포 발사 레버, 2-1 엘리베이터 레버). 닿으면 on 그림을 PulseSeconds 보였다가 off로 돌아온다.
        public const string CannonLeverType = "HES.Script.Object.For2_2.Switch";
        public const string ElevatorLeverType = "HES.Script.Object.For2_1.Switch";
        public const float LeverPulseSeconds = 0.3f;
        // 1-5 스위치(LDY HorizontalLockSwitch): 꺼짐/점등/눌림 3상태는 컴포넌트의 Phase를 읽어 따라간다.
        public const string LockSwitchType = "LDY.LockSwitch.HorizontalLockSwitch";
        // 짧은 이름으로 찾는 팀원 버튼(ButtonParent 계열). 같은 짧은 이름의 다른 클래스는 프로젝트에 없다.
        public const string AlwaysButtonType = "AlwaysButton";        // JJB.Script.AlwaysButton
        public const string LButtonType = "LButton";                  // HES.Script.Object.LButton
        public const string RButtonType = "RButton";                  // HES.Script.Object.RButton
        public const string CanonButtonType = "NormalBtnofCanon_HTY"; // 전역 네임스페이스

        public static readonly IReadOnlyList<ObjectAnimRule> All = new[] {
            // 버튼류: 트리거 진입/이탈을 HES 코드와 같은 조건으로 따라간다.
            Press("NormalButton", "NormalButton", "w1.button", ObjectAnimKind.PressLatch, AnyCollider,
                new ClipSpec("idle", true), new ClipSpec("pressed")),
            // 상자 전용 버튼: 눌림 표시도 상자일 때만. 래치/홀드는 버튼 설정을 따른다(드라이버가 읽음).
            Press("BoxOnlyButtonW1", BoxOnlyButtonType, "w1.button", ObjectAnimKind.PressLatch, BoxOnlyTrigger,
                new ClipSpec("idle", true), new ClipSpec("pressed")),
            Press("LongPressButton", "LongPressButton", "w1.long_press_button", ObjectAnimKind.PressHold, AnyCollider,
                new ClipSpec("idle", true), new ClipSpec("hold")),
            Press("BoxButtonW2", "ButtonBox", "w2.drop_zone", ObjectAnimKind.PressHold, BoxTag,
                new ClipSpec("idle", true), new ClipSpec("pressed")),
            // 1-3·1-4·1-5에 실제로 놓인 버튼 중 위 규칙에 없던 것(전엔 그림이 안 바뀌었다). 모두 태그를 보지 않는다.
            // JJB AlwaysButton(1-3 Button 프리팹, 긴 버튼 그림): 들어올 때마다 block을 켜고/끔 → 밟는 동안만 눌림 그림.
            Press("AlwaysButtonLong", AlwaysButtonType, "w1.long_press_button", ObjectAnimKind.PressHold, AnyCollider,
                new ClipSpec("idle", true), new ClipSpec("hold")),
            Press("AlwaysButtonW1", AlwaysButtonType, "w1.button", ObjectAnimKind.PressHold, AnyCollider,
                new ClipSpec("idle", true), new ClipSpec("pressed")),
            // HES LButton·RButton(Stage1_LRDoor 프리팹의 L/R): 진입·이탈마다 문에 신호 → 밟는 동안만 눌림 그림.
            Press("LButtonW1", LButtonType, "w1.button", ObjectAnimKind.PressHold, AnyCollider,
                new ClipSpec("idle", true), new ClipSpec("pressed")),
            Press("RButtonW1", RButtonType, "w1.button", ObjectAnimKind.PressHold, AnyCollider,
                new ClipSpec("idle", true), new ClipSpec("pressed")),
            // HTY NormalBtnofCanon_HTY(1-4: 씬에서 NormalButton 컴포넌트를 지우고 이것을 붙임): 한 번 밟으면 문이 꺼진 채 → 래치.
            // 이 코드에는 효과음 호출이 없어 드라이버가 HES NormalButton과 같게(진입·이탈마다) 버튼 소리를 낸다.
            new ObjectAnimRule("CanonButtonW1", CanonButtonType, "w1.button", ObjectAnimKind.PressLatch, AnyCollider,
                new ClipSpec("idle", true), new ClipSpec("pressed"), default, default, playsPressSfx: true),
            // 곰덫 생성 버튼: 월드 2 버튼(drop_zone)과 같은 그림, 밟는 동안만 눌림.
            Press("TrapSpawnButtonW2", TrapSpawnButtonType, "w2.drop_zone", ObjectAnimKind.PressHold, PlayerTag,
                new ClipSpec("idle", true), new ClipSpec("pressed")),

            // 신호 블록·바닥, W2 나무 행 블록: 그림만으로 찾는다(HES SwitchToInvisible/VisibleDoor에는 스크립트가 없다).
            Fade("SignalBlockW1", null, "w1.signal_block", "on", "appear", "disappear"),
            Fade("SignalFloorW1", null, "w1.signal_floor", "on", "appear", "disappear"),
            Fade("TreeRowBlockW2", null, "w2.tree_row_block", "on", "appear", "disappear"),

            // LRDoor: 한 번 꺼지면 다시 켜지지 않아 나타남은 없다.
            Fade("LrDoor", "LRDoor", "w1.wall_barrier", "idle", null, "vanish"),

            // 레버: HES Switch(풀 네임으로만 찾는다. For2_2.Switch도 클래스 이름이 Switch라 짧은 이름으로는 구분이 안 된다).
            Toggle("LeverW2", SwitchType, "w2.lever", "off", "on"),
            Toggle("LeverW3", SwitchType, "w3.lever", "off", "on"),
            Toggle("BulletSwitchW2", BulletSwitchType, "w2.lever", "off", "on"),

            // 이벤트형 레버(HES 코드는 상태를 저장하지 않고 닿을 때 이벤트만 낸다): 트리거 미러링으로 0.3초 on.
            Pulse("CannonLeverW2", CannonLeverType, "w2.lever", "off", "on", PlayerTag, LeverPulseSeconds),
            Pulse("ElevatorLeverW2", ElevatorLeverType, "w2.lever", "off", "on", PlayerTag, LeverPulseSeconds),

            // 1-5 LockSwitch: off(0) / lit(1-2 반복) / pressed(3-4)
            new ObjectAnimRule("LockSwitchW1", LockSwitchType, "w1.lockswitch", ObjectAnimKind.Phase, null,
                new ClipSpec("off"), new ClipSpec("pressed"), new ClipSpec("lit", true), default)
        };

        // (컴포넌트 타입 이름, 그림 ID)에 맞는 규칙. 컴포넌트가 없는 규칙은 componentType을 null로 찾는다.
        public static bool TryMatch(string componentType, string artId, out ObjectAnimRule rule) {
            foreach (var candidate in All) {
                if (candidate.ArtId != artId || candidate.ComponentType != componentType) continue;
                rule = candidate;
                return true;
            }

            rule = null;
            return false;
        }

        public static bool UsesComponentType(string typeName) {
            foreach (var rule in All)
                if (rule.ComponentType == typeName)
                    return true;

            return false;
        }

        // 클립이나 그림이 없어 이번에 연결하지 않은 것(메뉴 로그와 보고용).
        public static readonly IReadOnlyList<string> Unconnected = new[] {
            "W3 BoxButton(box_button): pressed 클립 없음",
            "W3 신호 블록(signal_block): disappear/appear 클립 없음(on 1프레임)",
            "문·버튼 문 열림(door): 열림 프레임 없음(정지 1프레임)",
            "W2 나타나는 블록(tree_row_block_dark): PPU 100이라 크기가 달라져 연결하지 않음",
            "W2 ok_button(NormalButtonStage2): PPU 100, 스테이지 씬에 놓이지 않음",
            "W1 레버/스위치: 월드1 씬에 Switch 오브젝트가 없어 그림 필요 없음(생기면 그림 필요)",
        };

        private static ObjectAnimRule Press(string id, string component, string art, ObjectAnimKind kind, string tag,
            ClipSpec idle, ClipSpec pressed) =>
            new ObjectAnimRule(id, component, art, kind, tag, idle, pressed, default, default);

        private static ObjectAnimRule Toggle(string id, string component, string art, string off, string on) =>
            new ObjectAnimRule(id, component, art, ObjectAnimKind.Toggle, AnyCollider, new ClipSpec(off), new ClipSpec(on), default, default);

        private static ObjectAnimRule Pulse(string id, string component, string art, string off, string on, string tag, float seconds) =>
            new ObjectAnimRule(id, component, art, ObjectAnimKind.Pulse, tag, new ClipSpec(off), new ClipSpec(on), default, default, seconds);

        private static ObjectAnimRule Fade(string id, string component, string art, string on, string appear, string disappear) =>
            new ObjectAnimRule(id, component, art, ObjectAnimKind.Visibility, null,
                new ClipSpec(on), default,
                appear != null ? new ClipSpec(appear) : default,
                new ClipSpec(disappear));
    }
}
