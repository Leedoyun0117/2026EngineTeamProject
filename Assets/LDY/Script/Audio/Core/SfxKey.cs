namespace LDY.Audio.Core {
    // 효과음 이벤트 키. 숫자는 저장된 SoundBank 에셋이 가리키므로 중간에 끼워 넣지 말고 맨 아래에 추가한다.
    public enum SfxKey {
        None = 0,

        // 캐릭터 · 메뉴
        Jump = 1,
        Death = 2,
        Restart = 3,
        AbilityAbsorb = 4,
        AbilityDiscard = 5,
        FileClear = 6,
        MenuClick = 7,
        MenuMove = 8,
        StageRun = 9,
        AltEnter = 10,
        AltReturn = 11,
        Footstep = 12,

        // 능력 사용
        AbilityPause = 20,
        AbilityPauseRelease = 21,
        AbilityCut = 22,
        AbilityDrag = 23,
        AbilityZoom = 24,
        AbilityAlpha = 25,
        AbilityCopy = 26,
        AbilityTab = 27,
        AbilityLight = 28,

        // 퍼즐 장치
        ButtonPress = 40,
        LeverSwitch = 41,
        SignalBlock = 42,
        ConditionDone = 43,
        CrusherHit = 44,
        CannonFire = 45,
        BearTrap = 46,
        GlassBreak = 47,
        PathBlockBreak = 48,

        // 루프(SfxLoop로 재생. SfxPlayer.Play 원샷용이 아님)
        BeeSwarm = 49,
        MoveLoop = 50
    }
}
