using System.IO;

namespace LDY.Flow.Core {
    // 시연용 해금 전에 진행도 파일을 옆에 떠 두고, 되돌릴 때 그대로 돌려놓는다.
    // 이미 떠 둔 것이 있으면 덮어쓰지 않는다(두 번 눌러도 처음 상태가 남는다).
    public sealed class ProgressSnapshot {
        public const string Suffix = ".before-demo";

        private readonly string _progressPath;

        public ProgressSnapshot(string progressPath) {
            _progressPath = progressPath;
        }

        public string Path => _progressPath + Suffix;
        public bool Exists => File.Exists(Path);

        // 새로 떴으면 true. 진행도 파일이 없었으면 빈 진행도를 떠 둔다.
        public bool Take() {
            if (Exists) return false;
            var directory = System.IO.Path.GetDirectoryName(Path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            if (File.Exists(_progressPath)) File.Copy(_progressPath, Path);
            else File.WriteAllText(Path, ProgressJson.Write(new ProgressModel()));
            return true;
        }

        // 떠 둔 것이 없으면 false. 있으면 진행도 파일을 바꾸고 떠 둔 파일을 지운다.
        public bool Restore() {
            if (!Exists) return false;
            if (File.Exists(_progressPath)) File.Delete(_progressPath);
            File.Move(Path, _progressPath);
            return true;
        }
    }
}
