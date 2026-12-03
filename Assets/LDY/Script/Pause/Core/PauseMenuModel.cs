using System;

namespace LDY.Pause.Core {
    public enum PauseItem {
        Resume,
        Restart,
        StageSelect,
        Volume
    }

    // 항목을 실행한 결과로 바깥(씬 흐름)이 해야 할 일. Resume은 모델이 이미 닫았다.
    public enum PauseAction {
        None,
        Resume,
        Restart,
        StageSelect
    }

    // 일시정지 메뉴의 상태(열림/닫힘, 선택 항목, 음량 칸). 엔진을 모른다.
    public sealed class PauseMenuModel {
        public const int VolumeSteps = 10;
        private static readonly int ItemCount = Enum.GetValues(typeof(PauseItem)).Length;

        public PauseMenuModel(int volumeStep) {
            VolumeStep = ClampStep(volumeStep);
        }

        public bool IsOpen { get; private set; }
        public PauseItem Selected { get; private set; }
        public int VolumeStep { get; private set; }
        public float Volume => VolumeOf(VolumeStep);

        // 열 때는 스테이지 안이고 씬 전환 중이 아닐 때만. 닫을 때도 전환 중에는 ESC를 무시한다.
        public static bool CanToggle(bool isOpen, bool inStage, bool loaderBusy) =>
            !loaderBusy && (isOpen || inStage);

        public static int StepOf(float volume) =>
            ClampStep((int)Math.Round(Math.Min(1f, Math.Max(0f, volume)) * VolumeSteps));

        public static float VolumeOf(int step) => ClampStep(step) / (float)VolumeSteps;

        // 바뀌었으면 true
        public bool Toggle(bool inStage, bool loaderBusy) {
            if (!CanToggle(IsOpen, inStage, loaderBusy)) return false;
            if (IsOpen) Close();
            else Open();
            return true;
        }

        public void Open() {
            IsOpen = true;
            Selected = PauseItem.Resume;
        }

        public void Close() => IsOpen = false;

        // 위(-1)/아래(+1). 끝에서는 반대쪽으로 돈다.
        public void Move(int direction) {
            if (!IsOpen || direction == 0) return;
            var next = ((int)Selected + Math.Sign(direction)) % ItemCount;
            Selected = (PauseItem)(next < 0 ? next + ItemCount : next);
        }

        // 현재 마스터 볼륨(0~1)에 칸을 맞춘다.
        public void SetVolume(float volume) => VolumeStep = StepOf(volume);

        // 음량 항목에서만 왼쪽(-1)/오른쪽(+1). 바뀌었으면 true
        public bool AdjustVolume(int direction) {
            if (!IsOpen || Selected != PauseItem.Volume || direction == 0) return false;
            var next = ClampStep(VolumeStep + Math.Sign(direction));
            if (next == VolumeStep) return false;
            VolumeStep = next;
            return true;
        }

        // 계속하기는 바로 닫는다. 다시 시작/스테이지 선택은 실제로 전환이 시작된 뒤에 바깥이 Close한다.
        public PauseAction Activate() {
            if (!IsOpen) return PauseAction.None;
            switch (Selected) {
                case PauseItem.Resume:
                    Close();
                    return PauseAction.Resume;
                case PauseItem.Restart: return PauseAction.Restart;
                case PauseItem.StageSelect: return PauseAction.StageSelect;
                default: return PauseAction.None;
            }
        }

        private static int ClampStep(int step) => Math.Min(VolumeSteps, Math.Max(0, step));
    }

    // 640x360 기준 화면을 정수 배율로만 늘린다.
    public static class PauseScale {
        public const float BaseWidth = 640f;
        public const float BaseHeight = 360f;

        public static int Factor(int screenWidth, int screenHeight) {
            var fit = Math.Min(screenWidth / BaseWidth, screenHeight / BaseHeight);
            return Math.Max(1, (int)Math.Floor(fit));
        }
    }
}
