using UnityAi.AppHost.Hosting.Unity;

var builder = DistributedApplication.CreateBuilder(args);

var gameBackend = builder.AddDotnetProject("game-backend", "../UnityAi.GameBackend/UnityAi.GameBackend.csproj")
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health");

builder.AddUnity(
        name: "unity-game",
        projectPath: "../../UnityGame",
        sceneName: "Assets/Scenes/SampleScene.unity")
    .WithBackend(gameBackend, endpointName: "http", environmentVariableName: "GAME_BACKEND_URL");

builder.Build().Run();
