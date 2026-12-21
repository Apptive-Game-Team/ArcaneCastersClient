using System.IO;

namespace LocalServer
{
    /// <summary>설치된 서버 묶음 하나.</summary>
    public sealed class InstalledBundle
    {
        public string Version;
        public string Platform;

        /// <summary><c>ac-game</c>(Windows는 <c>ac-game.exe</c>) 가 있는 폴더. 로컬 서버의 작업 directory 다.</summary>
        public string Root;
    }

    /// <summary>ArcaneCastersGameRust의 local-server 배포 묶음 규격.</summary>
    public static class LocalServerBundle
    {
        // Rust local launcher가 Java와 같은 profile 인자를 받는다. JVM 인자는 넘기지 않는다.
        public const string LaunchArguments = "--spring.profiles.active=local";

        public static string ExecutableName(bool windows) => windows ? "ac-game.exe" : "ac-game";

        public static string CacheDirectory(string root, string platform) =>
            Path.Combine(root, platform == "windows-arm64" ? "bundles-rust-windows-arm64" : "bundles-rust");

        // 같은 버전이면 네이티브 서버를 먼저 고른다. 기존 x64 설치는 ARM 전환 후에도 보존한다.
        public static InstalledBundle FindInstalled(string root, string preferred)
        {
            if (preferred == null) return null;
            InstalledBundle best = null;
            Search(preferred);
            if (preferred == "windows-arm64") Search("windows-x64");
            return best;

            void Search(string platform)
            {
                string cache = CacheDirectory(root, platform);
                if (!Directory.Exists(cache)) return;
                foreach (string directory in Directory.GetDirectories(cache))
                {
                    string version = Path.GetFileName(directory);
                    if (string.IsNullOrEmpty(version) || version.StartsWith(".")) continue;
                    if (best != null && LocalHostingRules.CompareVersions(version, best.Version) <= 0) continue;

                    string path = ResolveRoot(directory, platform == "windows-x64" || platform == "windows-arm64");
                    if (path != null) best = new InstalledBundle { Version = version, Platform = platform, Root = path };
                }
            }
        }

        /// <summary>직접 풀린 묶음과 local-server/ 아래 묶음을 지원한다. Java 묶음은 선택하지 않는다.</summary>
        public static string ResolveRoot(string directory, bool windows)
        {
            string executable = ExecutableName(windows);
            if (File.Exists(Path.Combine(directory, executable))) return directory;
            string nested = Path.Combine(directory, "local-server");
            return File.Exists(Path.Combine(nested, executable)) ? nested : null;
        }
    }
}
