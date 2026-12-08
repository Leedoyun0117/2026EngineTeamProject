using System.Collections.Generic;

namespace LDY.ObjectAnim {
    // 새 오브젝트 추가 시 여기 한 줄 + ObjectAnimArt 한 줄만
    public static class ObjectAnimRules {
        // HES NormalButton·LongPressButton·Switch는 태그 안 보고 아무 콜라이더에나 반응(ButtonParent의 Player 태그는 IsPressed에만 쓰임)
        // null = 아무 콜라이더
        public const string AnyCollider = null;
        public const string PlayerTag = "Player";
        public const string BoxTag = "Box"; // HES ButtonBox가 확인하는 태그
        public const string SwitchType = "HES.Script.Object.Switch";
        // 상자 전용 버튼은 태그가 아니라 컴포넌트로 판정해서 드라이버가 버튼 쪽에 물어보라는 표식
        public const string BoxOnlyTrigger = "#box-only";
        public const string BoxOnlyButtonType = "LDY.BoxButton.BoxOnlyButton";
        // 2-3 곰덫 버튼: 플레이어만 반응해야 해서(벌·곰덫 제외) 태그 확인. 그림은 월드 2 버튼과 동일
        public const string TrapSpawnButtonType = "LDY.TrapSpawn.TrapSpawnButton";
        // 2-2 포탄 스위치: 레버와 같은 이름의 private bool _isActive로 off/on. 그림은 W2 레버 임시 사용(과녁 그림 필요)
        public const string BulletSwitchType = "LDY.Cannonball.BulletSwitch";
        // 이벤트형 레버(2-2 대포 레버, 2-1 엘리베이터 레버): 닿을 때마다 1회 동작, on을 PulseSeconds 보였다가 off
        public const string CannonLeverType = "HES.Script.Object.For2_2.Switch";
        public const string ElevatorLeverType = "HES.Script.Object.For2_1.Switch";
        public const float LeverPulseSeconds = 0.3f;
        // 1-5 스위치: 컴포넌트 Phase로 3상태 추적
        public const string LockSwitchType = "LDY.LockSwitch.HorizontalLockSwitch";
        // 짧은 이름으로 찾는 팀원 버튼(ButtonParent 계열). 같은 짧은 이름의 다른 클래스는 프로젝트에 없음
        public const string AlwaysButtonType = "AlwaysButton"; // JJB.Script.AlwaysButton
        public const string LButtonType = "LButton"; // HES.Script.Object.LButton
        public const string RButtonType = "RButton"; // HES.Script.Object.RButton
        public const string CanonButtonType = "NormalBtnofCanon_HTY"; // 전역 네임스페이스

        public static readonly IReadOnlyList<ObjectAnimRule> All = new[] {
            // 버튼류: 트리거 진입/이탈을 HES 코드와 같은 조건으로 추적
            Press("NormalButton", "NormalButton", "w1.button", ObjectAnimKind.PressLatch, AnyCollider,
                new ClipSpec("idle", true), new ClipSpec("pressed")),
            // 눌림 표시도 상자일 때만. 래치/홀드는 버튼 설정 따름(드라이버가 읽음)
            Press("BoxOnlyButtonW1", BoxOnlyButtonType, "w1.button", ObjectAnimKind.PressLatch, BoxOnlyTrigger,
                new ClipSpec("idle", true), new ClipSpec("pressed")),
            Press("LongPressButton", "LongPressButton", "w1.long_press_button", ObjectAnimKind.PressHold, AnyCollider,
                new ClipSpec("idle", true), new ClipSpec("hold")),
            Press("BoxButtonW2", "ButtonBox", "w2.drop_zone", ObjectAnimKind.PressHold, BoxTag,
                new ClipSpec("idle", true), new ClipSpec("pressed")),
            // 1-3·1-4·1-5에 실제로 있는데 위 규칙에 없던 버튼(전엔 그림이 안 바뀌던 것들). 전부 태그 무시
            // JJB AlwaysButton(1-3 Button, 긴 버튼 그림): 진입마다 block 토글 → 밟는 동안만 눌림 그림
            Press("AlwaysButtonLong", AlwaysButtonType, "w1.long_press_button", ObjectAnimKind.PressHold, AnyCollider,
                new ClipSpec("idle", true), new ClipSpec("hold")),
            Press("AlwaysButtonW1", AlwaysButtonType, "w1.button", ObjectAnimKind.PressHold, AnyCollider,
                new ClipSpec("idle", true), new ClipSpec("pressed")),
            // HES LButton·RButton(Stage1_LRDoor의 L/R): 진입·이탈마다 문에 신호 → 밟는 동안만 눌림 그림
            Press("LButtonW1", LButtonType, "w1.button", ObjectAnimKind.PressHold, AnyCollider,
                new ClipSpec("idle", true), new ClipSpec("pressed")),
            Press("RButtonW1", RButtonType, "w1.button", ObjectAnimKind.PressHold, AnyCollider,
                new ClipSpec("idle", true), new ClipSpec("pressed")),
            // HTY NormalBtnofCanon_HTY(1-4에서 NormalButton 대신 붙음): 한 번 밟으면 문 꺼진 채 → 래치
            // 이 코드엔 SFX 호출이 없어서 드라이버가 HES NormalButton처럼(진입·이탈마다) 버튼 소리 재생
            new ObjectAnimRule("CanonButtonW1", CanonButtonType, "w1.button", ObjectAnimKind.PressLatch, AnyCollider,
                new ClipSpec("idle", true), new ClipSpec("pressed"), default, default, playsPressSfx: true),
            // 월드 2 버튼(drop_zone) 그림, 밟는 동안만 눌림
            Press("TrapSpawnButtonW2", TrapSpawnButtonType, "w2.drop_zone", ObjectAnimKind.PressHold, PlayerTag,
                new ClipSpec("idle", true), new ClipSpec("pressed")),

            // 신호 블록·바닥, W2 나무 행 블록: 스크립트가 없어서(HES SwitchToInvisible/VisibleDoor) 그림으로만 매칭
            Fade("SignalBlockW1", null, "w1.signal_block", "on", "appear", "disappear"),
            Fade("SignalFloorW1", null, "w1.signal_floor", "on", "appear", "disappear"),
            Fade("TreeRowBlockW2", null, "w2.tree_row_block", "on", "appear", "disappear"),

            // 한 번 꺼지면 다시 안 켜져서 나타남 없음
            Fade("LrDoor", "LRDoor", "w1.wall_barrier", "idle", null, "vanish"),

            // HES Switch는 풀네임으로만 매칭(For2_2.Switch도 클래스명이 Switch라 짧은 이름으론 구분 불가)
            Toggle("LeverW2", SwitchType, "w2.lever", "off", "on"),
            Toggle("LeverW3", SwitchType, "w3.lever", "off", "on"),
            Toggle("BulletSwitchW2", BulletSwitchType, "w2.lever", "off", "on"),

            // HES 코드가 상태를 저장 안 하고 닿을 때 이벤트만 내서 트리거 미러링으로 0.3초 on
            Pulse("CannonLeverW2", CannonLeverType, "w2.lever", "off", "on", PlayerTag, LeverPulseSeconds),
            Pulse("ElevatorLeverW2", ElevatorLeverType, "w2.lever", "off", "on", PlayerTag, LeverPulseSeconds),

            // off(0) / lit(1-2 반복) / pressed(3-4)
            new ObjectAnimRule("LockSwitchW1", LockSwitchType, "w1.lockswitch", ObjectAnimKind.Phase, null,
                new ClipSpec("off"), new ClipSpec("pressed"), new ClipSpec("lit", true), default)
        };

        // 컴포넌트 없는 규칙은 componentType null로 매칭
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

        // 클립·그림이 없어 이번에 연결 안 된 것(메뉴 로그·보고용)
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
