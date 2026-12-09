namespace LDY.Audio.Core {
    // 숫자는 SoundBank 에셋이 직렬화로 참조함 → 중간 삽입 금지, 항상 맨 아래에 추가
    public enum SfxKey {
        None = 0,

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

        AbilityPause = 20,
        AbilityPauseRelease = 21,
        AbilityCut = 22,
        AbilityDrag = 23,
        AbilityZoom = 24,
        AbilityAlpha = 25,
        AbilityCopy = 26,
        AbilityTab = 27,
        AbilityLight = 28,

        ButtonPress = 40,
        LeverSwitch = 41,
        SignalBlock = 42,
        ConditionDone = 43,
        CrusherHit = 44,
        CannonFire = 45,
        BearTrap = 46,
        GlassBreak = 47,
        PathBlockBreak = 48,

        // 루프 전용(SfxLoop로 재생, SfxPlayer.Play 원샷 아님)
        BeeSwarm = 49,
        MoveLoop = 50
    }
}
