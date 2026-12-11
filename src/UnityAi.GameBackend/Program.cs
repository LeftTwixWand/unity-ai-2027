using System.Collections.Concurrent;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddOpenApi();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();

app.UseCors();
app.MapDefaultEndpoints();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

var worldState = new ConcurrentDictionary<string, GameEntityState>(StringComparer.OrdinalIgnoreCase);

app.MapGet("/api/status", () => Results.Ok(new
{
    service = "UnityAi.GameBackend",
    status = "online",
    utcTime = DateTimeOffset.UtcNow,
    activeEntities = worldState.Count
}));

app.MapGet("/api/entities", () => Results.Ok(new
{
    count = worldState.Count,
    entities = worldState.Values.OrderBy(e => e.Id).ToArray()
}));

app.MapPost("/api/entities", (UpsertEntityRequest request, ILogger<Program> logger) =>
{
    var entity = new GameEntityState(
        Id: string.IsNullOrWhiteSpace(request.Id) ? Guid.NewGuid().ToString("N")[..8] : request.Id,
        Type: string.IsNullOrWhiteSpace(request.Type) ? "agent" : request.Type,
        X: request.X,
        Y: request.Y,
        Z: request.Z,
        UpdatedAtUtc: DateTimeOffset.UtcNow);

    worldState[entity.Id] = entity;
    GameBackendLogs.EntityUpdated(logger, entity.Id, entity.Type, entity.X, entity.Y, entity.Z);
    return Results.Ok(entity);
});

app.MapDelete("/api/entities/{id}", (string id) =>
    worldState.TryRemove(id, out _) ? Results.NoContent() : Results.NotFound());

app.Run();

internal sealed record UpsertEntityRequest(string? Id, string? Type, float X, float Y, float Z);

internal sealed record GameEntityState(string Id, string Type, float X, float Y, float Z, DateTimeOffset UpdatedAtUtc);

internal static partial class GameBackendLogs
{
    [LoggerMessage(
        EventId = 1001,
        Level = LogLevel.Information,
        Message = "Entity {EntityId} ({EntityType}) updated at ({X}, {Y}, {Z})")]
    public static partial void EntityUpdated(
        ILogger logger,
        string entityId,
        string entityType,
        float x,
        float y,
        float z);
}
