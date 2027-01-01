using System.Text.Json;

var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres");

// End-to-end tests set this, so they never write into the player's real progress or depend on the player's army.
var ephemeral = builder.Configuration["COACH_EPHEMERAL"] == "true";
if (!ephemeral) postgres.WithDataVolume("warhammer-coach-db");

var database = postgres.AddDatabase("coachdb");

var api = builder.AddDotnetProject("api", "../Api/Api.csproj")
    .WithReference(database)
    .WaitFor(database);

// The same settings file as tools/rules.py. Without it, or in a test, the app plays with the practice army.
var settings = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config", "warhammer-coach", "library.json");
if (!ephemeral && File.Exists(settings))
{
    using var library = JsonDocument.Parse(await File.ReadAllTextAsync(settings));
    api.WithEnvironment("Library__Account", library.RootElement.GetProperty("account").GetString()!);
}

builder.AddViteApp("ui", "../../../UI")
    .WithReference(api)
    .WaitFor(api)
    .WithEndpoint("http", endpoint => endpoint.Port = 5173);

builder.Build().Run();
