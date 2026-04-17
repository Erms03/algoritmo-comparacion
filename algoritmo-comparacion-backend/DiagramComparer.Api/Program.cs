using DiagramComparer.Core.Application;
using DiagramComparer.Core.Factories;
using DiagramComparer.Core.Normalization;
using DiagramComparer.Core.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddSingleton<IDiagramNormalizer, NormalizedJsonDiagramNormalizer>();
builder.Services.AddSingleton<IDiagramNormalizer, NormalizedXmlDiagramNormalizer>();
builder.Services.AddSingleton<IDiagramNormalizer, GraphMlDiagramNormalizer>();
builder.Services.AddSingleton<IDiagramNormalizerFactory, DiagramNormalizerFactory>();
builder.Services.AddSingleton<IDiagramComparisonService, DiagramComparisonService>();
builder.Services.AddSingleton<IMergeAnalysisService, MergeAnalysisService>();
builder.Services.AddSingleton<IMergeResolutionService, MergeResolutionService>();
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
