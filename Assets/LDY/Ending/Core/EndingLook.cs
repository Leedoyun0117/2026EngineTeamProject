namespace LDY.Ending.Core {
    // 구간(EndingFrame) → 화면 값(알파·진행도·위치). 뷰는 이 값만 받아 그린다. 엔진 타입을 쓰지 않는다.
    public static class EndingLook {
        // 복원 창이 위아래로 펼쳐지는 시간(초)
        public const float WindowPopSeconds = 0.15f;

        // 막대가 복원 구간의 이 비율에서 100%가 된다(나머지는 "100%"를 읽을 여유)
        public const float BarFillFraction = 0.85f;

        // 포인터 구간 시작에 중앙 캐릭터가 사라지고 포인터가 나타나는 시간(초)
        public const float PointerHandoffSeconds = 0.5f;

        // 화면을 덮는 검은 바탕. 기다림 0 → 암전 구간에 차오름 → 이후 1
        public static float BackdropAlpha(EndingFrame f) {
            if (f.Phase == EndingPhase.Delay) return 0f;
            if (f.Phase == EndingPhase.Blackout) return f.Progress;
            return 1f;
        }

        // 내용 위를 덮는 마지막 암전
        public static float CurtainAlpha(EndingFrame f) {
            if (f.Phase == EndingPhase.FadeOut) return f.Progress;
            return f.Phase == EndingPhase.Done ? 1f : 0f;
        }

        // 복원 창의 세로 펼침(0 = 닫힘, 1 = 열림)
        public static float WindowOpen(EndingFrame f) {
            if (f.Phase == EndingPhase.Restore) return WindowPopSeconds <= 0f ? 1f : Clamp01(f.Local / WindowPopSeconds);
            if (f.Phase == EndingPhase.WindowClose) return 1f - f.Progress;
            return 0f;
        }

        public static float BarProgress(EndingFrame f) {
            if (f.Phase < EndingPhase.Restore) return 0f;
            if (f.Phase > EndingPhase.Restore) return 1f;
            return Clamp01(f.Progress / BarFillFraction);
        }

        public static int Percent(EndingFrame f) => (int)(BarProgress(f) * 100f + 0.0001f);

        // 아이콘 index가 가장자리 → 캐릭터로 이동한 정도(0 = 출발 전, 1 = 도착). 막대를 따라 차례로 출발한다.
        // stagger: 첫 아이콘과 마지막 아이콘의 출발 차이(막대 진행 비율, 0~0.95)
        public static float IconTravel(EndingFrame f, int index, int count, float stagger) {
            if (count <= 0 || f.Phase < EndingPhase.Restore) return 0f;
            if (f.Phase > EndingPhase.Restore) return 1f;
            stagger = stagger < 0f ? 0f : stagger > 0.95f ? 0.95f : stagger;
            var start = count <= 1 ? 0f : stagger * index / (count - 1);
            var t = Clamp01((BarProgress(f) - start) / (1f - stagger));
            return SmoothStep(t);
        }

        // 캐릭터 알파. 복원 중에는 흐린 실루엣, 나타남 구간에 또렷해지고, 포인터 구간 시작에 사라진다.
        public static float CharacterAlpha(EndingFrame f) {
            switch (f.Phase) {
                case EndingPhase.Restore: return 0.15f + 0.35f * BarProgress(f);
                case EndingPhase.WindowClose: return 0.5f;
                case EndingPhase.Reveal: return 0.5f + 0.5f * f.Progress;
                case EndingPhase.Line1:
                case EndingPhase.Line2: return 1f;
                case EndingPhase.Pointer: return 1f - Clamp01(f.Local / PointerHandoffSeconds);
                default: return 0f;
            }
        }

        // 0 = 검은 실루엣, 1 = 원래 색
        public static float CharacterLight(EndingFrame f) {
            if (f.Phase < EndingPhase.Reveal) return 0f;
            if (f.Phase == EndingPhase.Reveal) return f.Progress;
            return 1f;
        }

        // 반짝임 진행도. 나타남 구간이 아니면 음수(숨김).
        public static float Sparkle(EndingFrame f) => f.Phase == EndingPhase.Reveal ? f.Progress : -1f;

        // 소프트웨어 포인터(캐릭터 그림) 알파
        public static float PointerAlpha(EndingFrame f) {
            if (f.Phase == EndingPhase.Pointer) return Clamp01(f.Local / PointerHandoffSeconds);
            return f.Phase == EndingPhase.FadeOut ? 1f : 0f;
        }

        // 글 한 줄의 보이는 글자 수와 알파. linePhase 구간에서만 보인다.
        // fadeAtEnd면 구간 끝 fadeSeconds 동안 사라진다(마지막 줄은 암전이 덮으므로 끄고 쓴다).
        public static void Line(EndingFrame f, EndingPhase linePhase, int length, float charsPerSecond, float fadeSeconds,
            bool fadeAtEnd, out int visible, out float alpha) {
            if (f.Phase != linePhase && !(linePhase == EndingPhase.Pointer && f.Phase == EndingPhase.FadeOut)) {
                visible = 0;
                alpha = 0f;
                return;
            }

            if (f.Phase == EndingPhase.FadeOut) {
                visible = length < 0 ? 0 : length;
                alpha = 1f;
                return;
            }

            visible = TypedCount(f.Local, charsPerSecond, length);
            alpha = 1f;
            if (!fadeAtEnd || fadeSeconds <= 0f) return;
            var left = f.Duration - f.Local;
            if (left < fadeSeconds) alpha = Clamp01(left / fadeSeconds);
        }

        // 타이핑: seconds 동안 드러난 글자 수. 속도가 0 이하면 한 번에 전부.
        public static int TypedCount(float seconds, float charsPerSecond, int length) {
            if (length <= 0) return 0;
            if (charsPerSecond <= 0f) return length;
            if (seconds <= 0f) return 0;
            var count = seconds * charsPerSecond;
            return count >= length ? length : (int)count;
        }

        public static int IconCount(int cleared, int max) {
            if (max < 0) max = 0;
            return cleared < 0 ? 0 : cleared > max ? max : cleared;
        }

        // 가운데가 원점인 사각형(가로 2*halfWidth, 세로 2*halfHeight, y 위가 +)의 둘레 위 점.
        // 왼쪽 위에서 시계 방향으로 count개를 고르게 놓는다(각 칸 가운데).
        public static void EdgePoint(int index, int count, float halfWidth, float halfHeight, out float x, out float y) {
            if (count <= 0) count = 1;
            var w = 2f * halfWidth;
            var h = 2f * halfHeight;
            var perimeter = 2f * (w + h);
            var d = perimeter * ((index % count + count) % count + 0.5f) / count;
            if (d < w) {
                x = -halfWidth + d;
                y = halfHeight;
                return;
            }

            d -= w;
            if (d < h) {
                x = halfWidth;
                y = halfHeight - d;
                return;
            }

            d -= h;
            if (d < w) {
                x = halfWidth - d;
                y = -halfHeight;
                return;
            }

            d -= w;
            x = -halfWidth;
            y = -halfHeight + d;
        }

        public static float SmoothStep(float t) {
            t = Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        public static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
