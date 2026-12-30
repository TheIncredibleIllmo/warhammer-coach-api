var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres");

// End-to-end tests set this, so they never write into the player's real progress.
if (builder.Configuration["COACH_EPHEMERAL"] != "true") postgres.WithDataVolume("warhammer-coach-db");

var database = postgres.AddDatabase("coachdb");

var api = builder.AddDotnetProject("api", "../Api/Api.csproj")
    .WithReference(database)
    .WaitFor(database);

builder.AddViteApp("ui", "../../../UI")
    .WithReference(api)
    .WaitFor(api)
    .WithEndpoint("http", endpoint => endpoint.Port = 5173);

builder.Build().Run();
