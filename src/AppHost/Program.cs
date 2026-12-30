var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres");

// End-to-end tests set this, so they never write into the player's real progress or depend on the player's army.
var ephemeral = builder.Configuration["COACH_EPHEMERAL"] == "true";
if (!ephemeral) postgres.WithDataVolume("warhammer-coach-db");

var database = postgres.AddDatabase("coachdb");

var api = builder.AddDotnetProject("api", "../Api/Api.csproj")
    .WithReference(database)
    .WaitFor(database);

if (ephemeral) api.WithEnvironment("Army__Folder", "no-folder");

builder.AddViteApp("ui", "../../../UI")
    .WithReference(api)
    .WaitFor(api)
    .WithEndpoint("http", endpoint => endpoint.Port = 5173);

builder.Build().Run();
