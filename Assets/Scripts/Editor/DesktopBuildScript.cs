using System;
using System.IO;
using System.Linq;
using System.Xml;
using Global.Serialization;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Produces a dedicated installation directory for the full-build updater.</summary>
public static class DesktopBuildScript
{
    public static void Build() => BuildDesktop(false);

    // itch.io용 앱은 Unity가 만든 실행 파일과 Info.plist를 유지하고 업데이터 설치 표시를 생략한다.
    public static void BuildItchMac() => BuildDesktop(true);

    private static void BuildDesktop(bool itch)
    {
        string platform = itch ? "osx-arm64" : Argument("-desktopPlatform");
        string output = itch ? "build/StandaloneOSX/StandaloneOSX.app" : Argument("-desktopBuildPath");
        string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", output));
        BuildTarget target;
        string executable;
        switch (platform)
        {
            case "win-x64": target = BuildTarget.StandaloneWindows64; executable = "ArcaneCasters.exe"; break;
            case "linux-x64": target = BuildTarget.StandaloneLinux64; executable = "ArcaneCasters"; break;
            case "osx-arm64":
                target = BuildTarget.StandaloneOSX;
                executable = "Contents/MacOS/ArcaneCasters";
                if (!root.EndsWith(".app", StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("macOS installation path must end with .app");
                break;
            default: throw new ArgumentException("Use win-x64, linux-x64 or osx-arm64");
        }
        string folder = target == BuildTarget.StandaloneOSX ? "ArcaneCasters.app" : "ArcaneCasters";
        if (!itch && !Path.GetFileName(root).Equals(folder, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Build into a dedicated directory named " + folder);
        if (Directory.Exists(root) && Directory.EnumerateFileSystemEntries(root).Any())
            throw new IOException("Use an empty dedicated build directory");
        PlaygroundBuildGuard.Validate();
        // Unity 2022.3 reads the Mac CPU selection from the OSXUniversal build settings.
        bool mac = target == BuildTarget.StandaloneOSX;
        string previousArchitecture = mac
            ? EditorUserBuildSettings.GetPlatformSettings("Standalone", "OSXUniversal", "Architecture")
            : null;
        try
        {
            if (mac)
                EditorUserBuildSettings.SetPlatformSettings("Standalone", "OSXUniversal", "Architecture", "ARM64");
            string path = target == BuildTarget.StandaloneOSX ? root : Path.Combine(root, executable);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                target = target, locationPathName = path, options = BuildOptions.None,
                extraScriptingDefines = itch && Environment.GetCommandLineArgs().Contains("-customDefines")
                    ? Argument("-customDefines").Split(';') : Array.Empty<string>()
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Desktop build failed: " + report.summary.result);
            if (itch) return;
            if (target == BuildTarget.StandaloneOSX)
                NormalizeMacExecutable(root);
            if (!File.Exists(Path.Combine(root, executable)))
                throw new IOException("Build executable does not match the updater layout");
            string marker = target == BuildTarget.StandaloneOSX ? "Contents/Resources/arcane-install.json" : "arcane-install.json";
            File.WriteAllText(Path.Combine(root, marker), JsonCodec.Serialize(new {
                schemaVersion = 1, appId = "arcane-casters", platform,
                version = PlayerSettings.bundleVersion, executable
            }));
        }
        finally
        {
            if (mac)
                EditorUserBuildSettings.SetPlatformSettings("Standalone", "OSXUniversal", "Architecture", previousArchitecture ?? "");
        }
    }

    internal static void NormalizeMacExecutable(string root)
    {
        string plistPath = Path.Combine(root, "Contents/Info.plist");
        var plist = new XmlDocument { XmlResolver = null };
        // Unity의 plist 선언을 다시 쓰면 Mono가 빈 DTD 내부 서브셋([])을 추가해 PlistBuddy가 읽지 못한다.
        using (var reader = XmlReader.Create(plistPath, new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore }))
            plist.Load(reader);
        var executable = plist.SelectSingleNode("/plist/dict/key[.='CFBundleExecutable']/following-sibling::*[1][self::string]");
        string name = executable?.InnerText;
        if (string.IsNullOrWhiteSpace(name) || name == "." || name == ".." || name.IndexOfAny(new[] { '/', '\\' }) >= 0)
            throw new InvalidDataException("macOS bundle has no valid CFBundleExecutable");
        string directory = Path.Combine(root, "Contents/MacOS");
        if (!File.Exists(Path.Combine(directory, name)))
            throw new FileNotFoundException("macOS bundle executable is missing", name);
        if (name == "ArcaneCasters") return;

        // productName은 저장 경로에도 쓰이므로 빌드 결과만 updater 규약에 맞춘다.
        // 변경된 번들은 updater 삽입 후 릴리스 패키징 단계에서 다시 서명한다.
        File.Move(Path.Combine(directory, name), Path.Combine(directory, "ArcaneCasters"));
        executable.InnerText = "ArcaneCasters";
        plist.Save(plistPath);
    }

    private static string Argument(string name)
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, name);
        if (index < 0 || index + 1 >= args.Length) throw new ArgumentException("Missing " + name);
        return args[index + 1];
    }
}
