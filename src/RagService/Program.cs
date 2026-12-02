using EnterpriseDocAI.RagService.Services;
using EnterpriseDocAI.Shared.AI;
using EnterpriseDocAI.Shared.Models;
using EnterpriseDocAI.Shared.Storage;

var builder = WebApplication.CreateBuilder(args);

var vectorPath = Path.GetFullPath(
    builder.Configuration["VectorStore:SharedFilePath"] ?? "../../.localdata/vectors.json",
    builder.Environment.ContentRootPath);

builder.Services.AddSingleton<IVectorStoreRepository>(_ => new FileBackedVectorStoreRepository(vectorPath));
builder.Services.AddEnterpriseSemanticKernel(builder.Configuration);
builder.Services.AddScoped<IRagOrchestrator, SemanticKernelRagOrchestrator>();

var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "RagService (.NET 8 + Semantic Kernel)" }));

app.MapPost("/api/rag/query", async (
    RagQueryRequest request,
    IRagOrchestrator orchestrator,
    CancellationToken ct) =>
{
    var response = await orchestrator.AskAsync(request, ct);
    return Results.Ok(response);
});

app.Run();
