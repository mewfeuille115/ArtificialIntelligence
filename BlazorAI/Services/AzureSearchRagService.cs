using Azure;
using Azure.Search.Documents;
using Azure.Search.Documents.Models;
using BlazorAI.RAG.Models;
using BlazorAI.RAG.Services;
using BlazorAI.Utilities;
using Microsoft.Extensions.AI;

namespace BlazorAI.Services;

public class AzureSearchRagService : IRagService
{
	private readonly string embeddingModel;
	private readonly IEmbeddingClientFactory embeddingClientFactory;
	private readonly SearchClient searchClient;

	public AzureSearchRagService(
		IConfiguration configuration,
		IEmbeddingClientFactory embeddingClientFactory)
	{
		this.embeddingClientFactory = embeddingClientFactory;
		embeddingModel = configuration["OpenAI:EmbeddingModel"] ?? AIModels.GetDefaultEmbeddingModel;

		var endpoint = configuration["AzureSearch:Endpoint"]!;
		var apiKey = configuration["AzureSearch:ApiKey"]!;
		var indexName = configuration["AzureSearch:IndexName"]!;

		searchClient = new SearchClient(
			new Uri(endpoint),
			indexName,
			new AzureKeyCredential(apiKey));
	}

	public Task Initialize(CancellationToken cancellationToken = default)
	{
		return Task.CompletedTask;
	}

	public async Task<List<SearchRagResult>> SearchRelevantContext(
		string question,
		int top = 3,
		float minScore = 0.5F,
		CancellationToken cancellationToken = default)
	{
		var embeddingGenerator = embeddingClientFactory.Create(embeddingModel);
		var embeddingQuestion = await embeddingGenerator.GenerateVectorAsync(question, cancellationToken: cancellationToken);

		var options = new SearchOptions
		{
			Size = top,
			Select = { nameof(RagDocument.Id),
				nameof(RagDocument.DocumentTitle),
				nameof(RagDocument.Text),
				nameof(RagDocument.FragmentNumber) },
			VectorSearch = new()
			{
				Queries =
				{
					new VectorizedQuery(embeddingQuestion)
					{
						KNearestNeighborsCount = top,
						Fields = {nameof(RagDocument.Embedding)}
					},
				},
			},
		};

		var response = await searchClient.SearchAsync<RagDocument>(null, options, cancellationToken);

		var results = new List<SearchRagResult>();

		await foreach (var item in response.Value.GetResultsAsync())
		{
			if (item.Score < minScore)
				continue;

			results.Add(new SearchRagResult(item.Document.DocumentTitle, item.Document.Text));
		}

		return results;
	}
}
