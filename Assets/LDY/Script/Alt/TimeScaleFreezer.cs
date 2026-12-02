namespace LDY.Script {
    public class TimeScaleFreezer : ITimeFreezer {
        public void Freeze() {
            if (!TimeFreeze.Holds(this))
                TimeFreeze.Hold(this);
        }

        public void Release() {
            if (TimeFreeze.Holds(this))
                TimeFreeze.Release(this);
        }
    }
}
