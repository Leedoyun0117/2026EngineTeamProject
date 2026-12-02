using System;
using UnityEngine;

namespace LDY.Crt {
    [Serializable]
    public struct CrtGrade {
        [Range(0f, 2f)] public float saturation;
        [Range(0.5f, 1.5f)] public float contrast;
        public Color tint;
        [Range(0f, 0.5f)] public float tintStrength;

        public static CrtGrade Neutral => new CrtGrade {
            saturation = 1f, contrast = 1f, tint = Color.white, tintStrength = 0f
        };

        public static CrtGrade Lerp(CrtGrade a, CrtGrade b, float t) => new CrtGrade {
            saturation = Mathf.Lerp(a.saturation, b.saturation, t),
            contrast = Mathf.Lerp(a.contrast, b.contrast, t),
            tint = Color.Lerp(a.tint, b.tint, t),
            tintStrength = Mathf.Lerp(a.tintStrength, b.tintStrength, t)
        };
    }

    // 화면 전체 CRT 효과와 챕터 색감 보정의 설정. 기본값은 약하게.
    [CreateAssetMenu(menuName = "LDY/Crt/Settings", fileName = ResourceName)]
    public sealed class CrtSettings : ScriptableObject {
        public const string ResourceName = "CrtSettings";
        private const string OffPrefKey = "LDY.Crt.Off";

        private static CrtSettings _shared;

        [Header("전체")]
        [Tooltip("끄면 렌더러 피처가 패스를 만들지 않는다(비용 0)")]
        [SerializeField] private bool enabled = true;
        [Tooltip("이 이름의 씬에서는 효과를 끈다(타이틀은 자체 CRT 화면이 있다)")]
        [SerializeField] private string[] excludedScenes = { "LDY_TitleScene" };

        [Header("스캔라인")]
        [SerializeField] [Range(0f, 0.5f)] private float scanlineIntensity = 0.08f;
        [Tooltip("화면 세로 전체의 줄 수. 1080p면 줄 하나가 3px")]
        [SerializeField] [Range(90f, 720f)] private float scanlineCount = 360f;

        [Header("비네팅")]
        [SerializeField] [Range(0f, 0.6f)] private float vignetteIntensity = 0.12f;
        [SerializeField] [Range(0.1f, 1f)] private float vignetteSoftness = 0.55f;

        [Header("색 번짐(가로 1px, 빨강은 왼쪽·파랑은 오른쪽)")]
        [SerializeField] [Range(0f, 0.5f)] private float colorBleed = 0.1f;

        [Header("챕터 색감")]
        [SerializeField] private bool gradeEnabled = true;
        [SerializeField] [Min(0f)] private float gradeBlendSeconds = 0.6f;
        [Tooltip("챕터(월드) 번호가 목록 밖이거나 스테이지 밖(선택 화면 등)일 때")]
        [SerializeField] private CrtGrade outsideGrade = CrtGrade.Neutral;
        [Tooltip("0번이 챕터 1. 연푸른 → 푸른 → 남색")]
        [SerializeField] private CrtGrade[] chapterGrades = DefaultGrades();

        public bool Enabled { get => enabled && !RuntimeOff; set => enabled = value; }
        public bool ConfigEnabled => enabled;
        public string[] ExcludedScenes => excludedScenes;
        public float ScanlineIntensity { get => scanlineIntensity; set => scanlineIntensity = value; }
        public float ScanlineCount { get => scanlineCount; set => scanlineCount = value; }
        public float VignetteIntensity { get => vignetteIntensity; set => vignetteIntensity = value; }
        public float VignetteSoftness { get => vignetteSoftness; set => vignetteSoftness = value; }
        public float ColorBleed { get => colorBleed; set => colorBleed = value; }
        public bool GradeEnabled { get => gradeEnabled; set => gradeEnabled = value; }
        public float GradeBlendSeconds => gradeBlendSeconds;
        public CrtGrade OutsideGrade => outsideGrade;
        public CrtGrade[] ChapterGrades => chapterGrades;

        // 실행 중 단축키로 끈 상태. 에셋은 건드리지 않고 PlayerPrefs에만 남긴다.
        public static bool RuntimeOff {
            get => PlayerPrefs.GetInt(OffPrefKey, 0) == 1;
            set { PlayerPrefs.SetInt(OffPrefKey, value ? 1 : 0); }
        }

        public static CrtSettings Shared {
            get {
                if (_shared != null) return _shared;
                _shared = Resources.Load<CrtSettings>(ResourceName);
                if (_shared != null) return _shared;
                _shared = CreateInstance<CrtSettings>();
                _shared.name = ResourceName + " (임시)";
                Debug.LogWarning("[Crt] Resources/" + ResourceName + " 없음. 메뉴 LDY/Crt/1. Create Settings Asset 실행 필요(임시 기본값 사용)");
                return _shared;
            }
        }

        public CrtGrade GradeForChapter(int chapter) {
            var i = chapter - 1;
            return chapterGrades != null && i >= 0 && i < chapterGrades.Length ? chapterGrades[i] : outsideGrade;
        }

        public bool IsExcluded(string sceneName) {
            if (excludedScenes == null) return false;
            foreach (var s in excludedScenes)
                if (s == sceneName) return true;
            return false;
        }

        private static CrtGrade[] DefaultGrades() => new[] {
            new CrtGrade { saturation = 1.0f, contrast = 1.0f, tint = new Color(0.78f, 0.90f, 1.00f), tintStrength = 0.06f },
            new CrtGrade { saturation = 1.0f, contrast = 1.02f, tint = new Color(0.55f, 0.74f, 1.00f), tintStrength = 0.09f },
            new CrtGrade { saturation = 0.92f, contrast = 1.05f, tint = new Color(0.36f, 0.45f, 0.85f), tintStrength = 0.12f }
        };
    }
}
