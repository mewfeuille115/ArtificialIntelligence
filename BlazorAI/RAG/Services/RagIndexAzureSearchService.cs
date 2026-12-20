using Azure;
using Azure.Search.Documents.Indexes;
using Azure.Search.Documents.Indexes.Models;
using BlazorAI.RAG.Models;

namespace BlazorAI.RAG.Services;

public class RagIndexAzureSearchService
{
	private readonly string indexName;
	private readonly SearchIndexClient indexClient;

	public RagIndexAzureSearchService(IConfiguration configuration)
	{
		var endpoint = configuration["AzureSearch:Endpoint"]!;
		var apiKey = configuration["AzureSearch:ApiKey"]!;
		indexName = configuration["AzureSearch:IndexName"]!;

		indexClient = new SearchIndexClient(
			new Uri(endpoint),
			new AzureKeyCredential(apiKey));
	}

	public async Task CreateIndexIfNotExists(CancellationToken cancellationToken = default)
	{
		var existing = await indexClient.GetIndexNamesAsync(cancellationToken).ToListAsync(cancellationToken);

		if (existing.Contains(indexName, StringComparer.OrdinalIgnoreCase))
		{
			await indexClient.DeleteIndexAsync(indexName, cancellationToken);
		}

		var fields = new FieldBuilder().Build(typeof(RagDocument));

		var vectorSearch = new VectorSearch
		{
			Profiles =
			{
				new VectorSearchProfile("vector-profile", "algoritmo-hnsw")
			},
			Algorithms =
			{
				new HnswAlgorithmConfiguration("algoritmo-hnsw")
			}
		};

		var index = new SearchIndex(indexName)
		{
			Fields = fields,
			VectorSearch = vectorSearch
		};

		await indexClient.CreateIndexAsync(index, cancellationToken);
	}
}
