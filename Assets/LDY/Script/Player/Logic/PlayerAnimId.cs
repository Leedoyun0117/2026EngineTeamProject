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

        // 구버전 잡기 동작. Push/Pull/Grip으로 나눠져 미사용, 직렬화 번호 유지용이라 삭제 금지
        Drag,
        Pull,
        Grip
    }
}
