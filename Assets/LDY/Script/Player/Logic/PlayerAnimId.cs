namespace LDY.Script {
    public enum PlayerAnimId {
        Idle,
        Walk,
        Run,
        SitDown,
        SitLoop,
        StandUp,
        Jump,
        Fall,
        Grab,
        RopeHang,
        RopeClimb,
        RopeClimbDown,
        Push,
        Land,
        Trapped,
        Death,

        // 예전 잡기 한 동작. 지금은 Push/Pull/Grip으로 나눠 상태기계가 쓰지 않는다(직렬화 번호 유지용).
        Drag,
        Pull,
        Grip
    }
}
