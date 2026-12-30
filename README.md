# API

.NET 10 back end. Design: [docs/backend-design.md](../docs/backend-design.md).

```bash
dotnet build
dotnet test --project tests/Api.UnitTests
dotnet test --project tests/Api.IntegrationTests   # needs Docker
dotnet ef migrations add <Name> --project src/Api --output-dir Data/Migrations
```

Building also refreshes `openapi/Api.json`, the contract the UI is typed from.
