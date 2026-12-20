using BlazorAI.RAG.Models;

namespace BlazorAI.RAG.Services;

public interface IRagService
{
	Task Initialize(CancellationToken cancellationToken = default);
	Task<List<SearchRagResult>> SearchRelevantContext(
		string question,
		int top = 3,
		float minScore = 0.5f,
		CancellationToken cancellationToken = default);
}
