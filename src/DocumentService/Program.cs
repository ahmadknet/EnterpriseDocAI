using System.Collections.Concurrent;
using EnterpriseDocAI.Shared.Events;
using EnterpriseDocAI.Shared.Messaging;
using EnterpriseDocAI.Shared.Models;

var builder = WebApplication.CreateBuilder(args);

var queuePath = Path.GetFullPath(
    builder.Configuration["ServiceBus:QueueFilePath"] ?? "../../.localdata/servicebus-queue.jsonl",
    builder.Environment.ContentRootPath);

builder.Services.AddSingleton<IMessagePublisher>(_ => new FileQueueMessageBus(queuePath));

var app = builder.Build();

var documents = new ConcurrentDictionary<Guid, DocumentMetadata>();

app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "DocumentService" }));

app.MapGet("/api/documents", () => Results.Ok(documents.Values.OrderByDescending(d => d.UploadedAt)));

app.MapPost("/api/documents/upload", async (
    UploadDocumentRequest request,
    IMessagePublisher publisher,
    CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.FileName) || string.IsNullOrWhiteSpace(request.Content))
        return Results.BadRequest("FileName and Content are required.");

    var docId = Guid.NewGuid();
    var now = DateTimeOffset.UtcNow;
    var tenantId = string.IsNullOrWhiteSpace(request.TenantId) ? "default" : request.TenantId;

    var metadata = new DocumentMetadata(
        docId,
        request.FileName,
        tenantId,
        "text/plain",
        now,
        "QueuedForIngestion");

    documents[docId] = metadata;

    await publisher.PublishDocumentUploadedAsync(
        new DocumentUploadedEvent(docId, request.FileName, tenantId, request.Content, now),
        ct);

    return Results.Accepted($"/api/documents/{docId}", metadata);
});

app.Run();

public sealed record UploadDocumentRequest(string FileName, string Content, string? TenantId = "default");
