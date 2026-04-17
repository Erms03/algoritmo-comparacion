using DiagramComparer.Core.Application;
using DiagramComparer.Core.Factories;
using DiagramComparer.Core.Normalization;
using DiagramComparer.Core.Services;
using DiagramComparer.Api.Persistence;
using System.Text.Json;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddSingleton<IDiagramNormalizer, NormalizedJsonDiagramNormalizer>();
builder.Services.AddSingleton<IDiagramNormalizer, NormalizedXmlDiagramNormalizer>();
builder.Services.AddSingleton<IDiagramNormalizer, GraphMlDiagramNormalizer>();
builder.Services.AddSingleton<IDiagramNormalizerFactory, DiagramNormalizerFactory>();
builder.Services.AddSingleton<IDiagramComparisonService, DiagramComparisonService>();
builder.Services.AddSingleton<IMergeAnalysisService, MergeAnalysisService>();
builder.Services.AddSingleton<IMergeResolutionService, MergeResolutionService>();
builder.Services.Configure<MongoHistoryOptions>(builder.Configuration.GetSection("MongoHistory"));
builder.Services.AddSingleton<IOperationHistoryRepository, MongoOperationHistoryRepository>();
builder.Services.AddSingleton<IOperationHistoryService, OperationHistoryService>();
builder.Services.AddSingleton<IDiagramComparisonFacade, DiagramComparisonFacade>();
builder.Services.AddSingleton<IDiagramMergeFacade, DiagramMergeFacade>();
builder.Services.AddSingleton<IDiagramConflictResolutionFacade, DiagramConflictResolutionFacade>();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
