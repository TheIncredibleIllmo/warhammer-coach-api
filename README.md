# API

.NET 10 back end of Road to 1000, a coach for new Warhammer 40,000 players. Design: [docs/backend-design.md](https://github.com/TheIncredibleIllmo/warhammer-coach/blob/main/docs/backend-design.md).

```bash
dotnet build
dotnet test --project tests/Api.UnitTests
dotnet test --project tests/Api.IntegrationTests   # needs Docker
dotnet ef migrations add <Name> --project src/Api --output-dir Data/Migrations
```

Building also refreshes `openapi/Api.json`, the contract the UI is typed from. Commit it with the change.

`src/AppHost` starts the database, this API and the UI. It looks for the UI in a folder `UI` beside this one.

> Unofficial fan project, not affiliated with Games Workshop.
