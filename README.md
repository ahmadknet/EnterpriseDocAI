# EnterpriseDocAI (.NET 8 + Semantic Kernel Edition)

A complete enterprise Retrieval-Augmented Generation (RAG) microservices solution implemented in C# (.NET 8) with Microsoft Semantic Kernel, YARP API Gateway, Azure Service Bus messaging, Angular frontend, and Helm deployment charts.

## Architecture Overview

1. **Gateway (`src/Gateway`)**: ASP.NET Core + YARP reverse proxy routing `/api/documents/*` to `DocumentService` and `/api/rag/*` to `RagService`.
2. **DocumentService (`src/DocumentService`)**: Handles document upload, metadata persistence, and publishes `DocumentUploadedEvent` messages via Service Bus.
3. **IngestionWorker (`src/IngestionWorker`)**: Background `BackgroundService` consuming `DocumentUploadedEvent`, splitting document text into chunks, generating embeddings via Semantic Kernel, and upserting vectors into the vector store.
4. **RagService (`src/RagService`)**: Pure .NET 8 ASP.NET Core Web API using Microsoft Semantic Kernel (`ITextEmbeddingGenerationService` + `IChatCompletionService`) to embed queries, retrieve top-k chunks, and generate grounded answers with citations.
5. **Shared (`src/Shared`)**: Shared DTOs, domain events, chunking utilities, and vector store contracts/in-memory implementation (swappable for Qdrant/Azure AI Search).
6. **Frontend (`frontend`)**: Angular 18 standalone application for uploading documents and querying the RAG assistant.
7. **Deploy (`deploy`)**: Azure Service Bus topology definition and Kubernetes Helm chart (`deploy/helm/docai`).

## Quick Start (Local Development)

### Prerequisites
- .NET 8 SDK
- Node.js 20+ (optional, for Angular frontend)
- OpenAI or Azure OpenAI API key (optional — falls back to deterministic local mock embedding/chat if unset so you can test end-to-end immediately!)

### Running the Backend Services
Open four terminals from the repository root:

```bash
# Terminal 1: RagService (Port 5002)
dotnet run --project src/RagService

# Terminal 2: DocumentService (Port 5001)
dotnet run --project src/DocumentService

# Terminal 3: IngestionWorker
dotnet run --project src/IngestionWorker

# Terminal 4: Gateway (Port 5000)
dotnet run --project src/Gateway
```

### Running Unit Tests
```bash
dotnet test
```
