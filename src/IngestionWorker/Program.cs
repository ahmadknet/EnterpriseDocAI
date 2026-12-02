using EnterpriseDocAI.IngestionWorker;
using EnterpriseDocAI.Shared.AI;
using EnterpriseDocAI.Shared.Messaging;
using EnterpriseDocAI.Shared.Storage;

var builder = Host.CreateApplicationBuilder(args);

var queuePath = Path.GetFullPath(
    builder.Configuration["ServiceBus:QueueFilePath"] ?? "../../.localdata/servicebus-queue.jsonl",
    builder.Environment.ContentRootPath);

var vectorPath = Path.GetFullPath(
    builder.Configuration["VectorStore:SharedFilePath"] ?? "../../.localdata/vectors.json",
    builder.Environment.ContentRootPath);

builder.Services.AddSingleton<IMessageConsumer>(_ => new FileQueueMessageBus(queuePath));
builder.Services.AddSingleton<IVectorStoreRepository>(_ => new FileBackedVectorStoreRepository(vectorPath));
builder.Services.AddEnterpriseSemanticKernel(builder.Configuration);
builder.Services.AddHostedService<DocumentIngestionBackgroundService>();

var host = builder.Build();
host.Run();
