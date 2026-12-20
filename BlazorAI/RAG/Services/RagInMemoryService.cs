using BlazorAI.RAG.Models;
using BlazorAI.Utilities;
using CommunityToolkit.VectorData.InMemory;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.VectorData;

namespace BlazorAI.RAG.Services;

public class RagInMemoryService(
		DocumentsInMemoryService documentsInMemoryService,
		IEmbeddingClientFactory embeddingClientFactory,
		InMemoryVectorStore vectorStore,
		IConfiguration configuration
	) : IRagService
{
	private string embeddingModel = configuration["OpenAI:EmbeddingModel"] ?? AIModels.GetDefaultEmbeddingModel;

	public void SetEmbeddingModel(string model) => embeddingModel = model;

	private readonly VectorStoreCollection<Guid, DocumentFragmentVector> collection =
		vectorStore.GetCollection<Guid, DocumentFragmentVector>("documents");

	private bool initialized;

	public async Task Initialize(CancellationToken cancellationToken = default)
	{
		if (initialized)
		{
			return;
		}

		await collection.EnsureCollectionExistsAsync(cancellationToken);

		var embeddingGenerator = embeddingClientFactory.Create(embeddingModel);
		var documents = documentsInMemoryService.GetDocuments();

		foreach (var document in documents)
		{
			var fragments = document.Content
				.Split("\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
				.ToList();

			foreach (var fragment in fragments)
			{
				var vector = await embeddingGenerator.GenerateVectorAsync(
					fragment,
					cancellationToken: cancellationToken);

				var registry = new DocumentFragmentVector
				{
					Id = Guid.NewGuid(),
					DocumentTitle = document.Title,
					Text = fragment,
					Embedding = vector,
				};

				await collection.UpsertAsync(registry, cancellationToken);
			}
		}

		initialized = true;
	}

	public async Task<List<SearchRagResult>> SearchRelevantContext(
		string question,
		int top = 3,
		float minScore = 0.5f,
		CancellationToken cancellationToken = default)
	{
		await Initialize(cancellationToken);

		var embeddingGenerator = embeddingClientFactory.Create(embeddingModel);
		var embeddingQuestion = await embeddingGenerator.GenerateVectorAsync(
			question,
			cancellationToken: cancellationToken);

		var results = await collection.SearchAsync(
				embeddingQuestion,
				top: top,
				cancellationToken: cancellationToken)
			.Where(result =>
			{
				return result.Score >= minScore;
			})
			.Select(result => new SearchRagResult(result.Record.DocumentTitle, result.Record.Text))
			.ToListAsync(cancellationToken);

		return results;
	}
}
