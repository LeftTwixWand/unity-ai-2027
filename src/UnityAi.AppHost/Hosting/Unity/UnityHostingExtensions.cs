using Aspire.Hosting.ApplicationModel;

namespace UnityAi.AppHost.Hosting.Unity;

internal sealed record UnityService(
    IDistributedApplicationBuilder Builder,
    string Name,
    IResourceBuilder<ExecutableResource> ExecutableResource,
    string ProjectPath);

internal static class UnityHostingExtensions
{
    public static UnityService AddUnity(
        this IDistributedApplicationBuilder builder,
        string name,
        string projectPath,
        string? sceneName = null,
        string? customUnityEditorPath = null)
    {
        string absoluteProjectPath = Path.IsPathRooted(projectPath)
            ? Path.GetFullPath(projectPath)
            : Path.GetFullPath(Path.Combine(builder.AppHostDirectory, projectPath));

        if (!Directory.Exists(absoluteProjectPath))
        {
            throw new DirectoryNotFoundException($"Unity project not found at: {absoluteProjectPath}");
        }

        string? unityEditorPath = UnityEditorPathResolver.GetUnityEditorPath(absoluteProjectPath, customUnityEditorPath);

        if (string.IsNullOrEmpty(unityEditorPath))
        {
            throw new InvalidOperationException(
                $"Unity Editor not found for project '{absoluteProjectPath}'. Install the required Editor via `unity projects require \"{absoluteProjectPath}\"` or set UNITY_EDITOR_PATH.");
        }

        List<string> args = ["-projectPath", absoluteProjectPath];

        if (!string.IsNullOrWhiteSpace(sceneName))
        {
            args.Add("-openfile");
            args.Add(Path.Combine(absoluteProjectPath, sceneName.Replace('/', Path.DirectorySeparatorChar)));
        }

        bool autoStartEditor = !string.Equals(
            builder.Configuration["Unity:AutoStart"],
            "false",
            StringComparison.OrdinalIgnoreCase);

        IResourceBuilder<ExecutableResource> executable = builder
            .AddExecutable(name, unityEditorPath, absoluteProjectPath, [.. args])
            .WithEnvironment("UNITY_PROJECT_PATH", absoluteProjectPath);

        if (!autoStartEditor)
        {
            executable.WithExplicitStart();
        }

        return new UnityService(builder, name, executable, absoluteProjectPath);
    }

    public static IResourceBuilder<ExecutableResource> WithBackend(
        this UnityService unity,
        IResourceBuilder<IResourceWithEndpoints> backend,
        string endpointName = "http",
        string environmentVariableName = "GAME_BACKEND_URL")
    {
        return unity.ExecutableResource
            .WithEnvironment(environmentVariableName, backend.GetEndpoint(endpointName))
            .WaitFor(backend);
    }

    public static IResourceBuilder<T> WithUnityProject<T>(
        this IResourceBuilder<T> builder,
        UnityService unity) where T : IResourceWithEnvironment
    {
        return builder.WithEnvironment("UNITY_PROJECT_PATH", unity.ProjectPath);
    }
}
