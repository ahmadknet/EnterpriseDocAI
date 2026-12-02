using EnterpriseDocAI.Shared.Models;

namespace EnterpriseDocAI.RagService.Services;

public interface IRagOrchestrator
{
    Task<RagQueryResponse> AskAsync(RagQueryRequest request, CancellationToken cancellationToken = default);
}
