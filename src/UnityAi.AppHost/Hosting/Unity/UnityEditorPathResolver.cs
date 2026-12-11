using System.Runtime.InteropServices;

namespace UnityAi.AppHost.Hosting.Unity;

internal static class UnityEditorPathResolver
{
    public static string? GetRequiredEditorVersion(string projectPath)
    {
        string versionFile = Path.Combine(projectPath, "ProjectSettings", "ProjectVersion.txt");
        if (!File.Exists(versionFile))
        {
            return null;
        }

        foreach (string line in File.ReadLines(versionFile))
        {
            const string prefix = "m_EditorVersion:";
            if (line.StartsWith(prefix, StringComparison.Ordinal))
            {
                return line[prefix.Length..].Trim();
            }
        }

        return null;
    }

    public static string? GetUnityEditorPath(string projectPath, string? customPath = null)
    {
        if (!string.IsNullOrEmpty(customPath) && File.Exists(customPath))
        {
            return customPath;
        }

        string? envOverride = Environment.GetEnvironmentVariable("UNITY_EDITOR_PATH");
        if (!string.IsNullOrEmpty(envOverride) && File.Exists(envOverride))
        {
            return envOverride;
        }

        string? requiredVersion = GetRequiredEditorVersion(projectPath);

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return GetWindowsUnityPath(requiredVersion);
        }

        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            return GetMacOSUnityPath(requiredVersion);
        }

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            return GetLinuxUnityPath(requiredVersion);
        }

        return null;
    }

    private static string? GetWindowsUnityPath(string? requiredVersion)
    {
        string hubPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "Unity", "Hub", "Editor");

        string? matched = ResolveFromHubDirectory(
            hubPath,
            requiredVersion,
            versionDir => Path.Combine(versionDir, "Editor", "Unity.exe"));

        if (matched is not null)
        {
            return matched;
        }

        string standaloneUnityPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "Unity", "Editor", "Unity.exe");

        return File.Exists(standaloneUnityPath) ? standaloneUnityPath : null;
    }

    private static string? GetMacOSUnityPath(string? requiredVersion)
    {
        const string hubPath = "/Applications/Unity/Hub/Editor";
        string? matched = ResolveFromHubDirectory(
            hubPath,
            requiredVersion,
            versionDir => Path.Combine(versionDir, "Unity.app", "Contents", "MacOS", "Unity"));

        if (matched is not null)
        {
            return matched;
        }

        const string standaloneUnityPath = "/Applications/Unity/Unity.app/Contents/MacOS/Unity";
        return File.Exists(standaloneUnityPath) ? standaloneUnityPath : null;
    }

    private static string? GetLinuxUnityPath(string? requiredVersion)
    {
        string hubPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Unity", "Hub", "Editor");

        return ResolveFromHubDirectory(
            hubPath,
            requiredVersion,
            versionDir => Path.Combine(versionDir, "Editor", "Unity"));
    }

    private static string? ResolveFromHubDirectory(
        string hubPath,
        string? requiredVersion,
        Func<string, string> binarySelector)
    {
        if (!Directory.Exists(hubPath))
        {
            return null;
        }

        if (!string.IsNullOrEmpty(requiredVersion))
        {
            string exactBinary = binarySelector(Path.Combine(hubPath, requiredVersion));
            if (File.Exists(exactBinary))
            {
                return exactBinary;
            }
        }

        foreach (string versionDir in Directory.GetDirectories(hubPath).OrderByDescending(d => d, StringComparer.OrdinalIgnoreCase))
        {
            string binary = binarySelector(versionDir);
            if (File.Exists(binary))
            {
                return binary;
            }
        }

        return null;
    }
}
