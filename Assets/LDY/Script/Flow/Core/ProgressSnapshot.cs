using System.IO;

namespace LDY.Flow.Core {
    // 시연용 해금 전 진행도 백업·복원
    // 이미 백업이 있으면 덮어쓰지 않음(두 번 눌러도 최초 상태 보존)
    public sealed class ProgressSnapshot {
        public const string Suffix = ".before-demo";

        private readonly string _progressPath;

        public ProgressSnapshot(string progressPath) {
            _progressPath = progressPath;
        }

        public string Path => _progressPath + Suffix;
        public bool Exists => File.Exists(Path);

        // 새로 백업했으면 true. 진행도 파일이 없었으면 빈 진행도로 백업
        public bool Take() {
            if (Exists) return false;
            var directory = System.IO.Path.GetDirectoryName(Path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            if (File.Exists(_progressPath)) File.Copy(_progressPath, Path);
            else File.WriteAllText(Path, ProgressJson.Write(new ProgressModel()));
            return true;
        }

        // 백업 없으면 false. 있으면 복원 후 백업 파일 삭제
        public bool Restore() {
            if (!Exists) return false;
            if (File.Exists(_progressPath)) File.Delete(_progressPath);
            File.Move(Path, _progressPath);
            return true;
        }
    }
}
