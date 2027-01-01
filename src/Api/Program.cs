using System.Text.Json.Serialization;
using Api.Common;
using Api.Data;
using Api.Features.Armies;
using Api.Features.Battlefield;
using Api.Features.Codex;
using Api.Features.Formats;
using Api.Features.Lessons;
using Api.Features.Opponents;
using Api.Features.Players;
using Api.Features.Rules;
using Api.Features.Stratagems;
using Api.Features.Training;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddNpgsqlDbContext<AppDbContext>("coachdb");
builder.Services.AddOpenApi(o =>
{
    o.CreateSchemaReferenceId = SchemaNames.For;
    o.AddSchemaTransformer(Schemas.Complete);
});
builder.Services.AddProblemDetails();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
// Numbers stay numbers in the OpenAPI document, so the UI gets clean types.
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
    o.SerializerOptions.RespectNullableAnnotations = true;
});
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false); // 400 in every environment

builder.Services.AddSingleton<ILibrarySource>(builder.Configuration["Library:Account"] is { Length: > 0 } account
    ? BlobSource.Of(account)
    : new FolderSource(builder.Configuration["Library:Folder"] ?? "")); // without either: an empty library, the practice army
builder.Services.AddSingleton<Library>();
builder.Services.AddSingleton<ArmyFolder>();
builder.Services.AddSingleton<BattlefieldBook>();
builder.Services.AddSingleton<ArmyFiles>();
builder.Services.AddScoped<ArmySource>();
builder.Services.AddScoped<IPlayerRepository, PlayerRepository>();
builder.Services.AddScoped<ITrainingRepository, TrainingRepository>();
builder.Services.AddScoped<StartSession.Handler>();
builder.Services.AddScoped<AnswerCard.Handler>();
builder.Services.AddScoped<GetProgress.Handler>();
builder.Services.AddScoped<FinishLesson.Handler>();
builder.Services.AddScoped<SavePlace.Handler>();
builder.Services.AddScoped<ILessonRepository, LessonRepository>();

var app = builder.Build();

app.UseExceptionHandler(); // only for what nobody expects: see Result
app.UseLanguages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
}

var api = app.MapGroup("/api");
ListFormats.Map(api);
GetPlayer.Map(api);
SavePlayer.Map(api);
StartSession.Map(api);
AnswerCard.Map(api);
GetProgress.Map(api);
ListLessons.Map(api);
GetLesson.Map(api);
FinishLesson.Map(api);
SavePlace.Map(api);
ForgetPlace.Map(api);
GetArmy.Map(api);
GetUnit.Map(api);
GetArmyList.Map(api);
SaveArmyList.Map(api);
ForgetArmyList.Map(api);
GetPlan.Map(api);
GetSwaps.Map(api);
GetRule.Map(api);
ListStratagems.Map(api);
GetCodex.Map(api);
GetBattlefield.Map(api);
GetBattlefieldMap.Map(api);
ListOpponents.Map(api);
GetOpponent.Map(api);

app.Run();

public partial class Program;
