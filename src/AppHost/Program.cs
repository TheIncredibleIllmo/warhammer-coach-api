var builder = DistributedApplication.CreateBuilder(args);

var database = builder.AddPostgres("postgres")
    .WithDataVolume()
    .AddDatabase("coachdb");

builder.AddDotnetProject("api", "../Api/Api.csproj")
    .WithReference(database)
    .WaitFor(database);

builder.Build().Run();
