using Azure;
using Azure.Search.Documents;
using BlazorAI.RAG.Models;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.AI;

namespace BlazorAI.RAG.Services;

public class VectorStoreClientAzureSearch : IVectorStore
{
	private readonly IEmbeddingClientFactory embeddingClientFactory;
	private readonly RagIndexAzureSearchService indexService;
	private readonly SearchClient searchClient;

	public VectorStoreClientAzureSearch(
		IConfiguration configuration,
		IEmbeddingClientFactory embeddingClientFactory,
		RagIndexAzureSearchService indexService)
	{
		this.embeddingClientFactory = embeddingClientFactory;
		this.indexService = indexService;

		var endpoint = configuration["AzureSearch:Endpoint"]!;
		var apiKey = configuration["AzureSearch:ApiKey"]!;
		var indexName = configuration["AzureSearch:IndexName"]!;

		searchClient = new SearchClient(
			new Uri(endpoint),
			indexName,
			new AzureKeyCredential(apiKey));
	}

	public async Task UploadFiles(
		List<IBrowserFile> files,
		string embeddingModel,
		CancellationToken cancellationToken = default)
	{
		if (files is null || files.Count == 0)
		{
			return;
		}

		await indexService.CreateIndexIfNotExists(cancellationToken);

		var embeddingGenerator = embeddingClientFactory.Create(embeddingModel);

		var documents = new List<RagDocument>();

		foreach (var file in files)
		{
			using var reader = new StreamReader(
				 file.OpenReadStream(maxAllowedSize: 10 * 1024 * 1024, cancellationToken: cancellationToken));

			var content = await reader.ReadToEndAsync(cancellationToken);

			var fragments = DivideInFragments(content, 1200);

			for (int i = 0; i < fragments.Count; i++)
			{
				var embedding = await embeddingGenerator.GenerateVectorAsync(fragments[i],
													cancellationToken: cancellationToken);

				var validName = Path.GetFileNameWithoutExtension(file.Name).Replace(" ", "-");

				documents.Add(new RagDocument
				{
					Id = $"{validName}-{i}-{Guid.NewGuid()}",
					DocumentTitle = file.Name,
					Text = fragments[i],
					FragmentNumber = i,
					Embedding = embedding.ToArray()
				});

			}

		}

		if (documents.Count > 0)
		{
			await searchClient.UploadDocumentsAsync(documents, cancellationToken: cancellationToken);
		}
	}

	private static List<string> DivideInFragments(string text, int maxCharacters)
	{
		var paragraphs = text
			.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

		var result = new List<string>();
		var current = string.Empty;

		foreach (var paragraph in paragraphs)
		{
			var candidate = string.IsNullOrWhiteSpace(current)
							? paragraph
							: current + "\n" + paragraph;

			if (candidate.Length > maxCharacters)
			{
				if (!string.IsNullOrWhiteSpace(current))
				{
					result.Add(current);
				}

				current = paragraph;
			}
			else
			{
				current = candidate;
			}
		}

		if (!string.IsNullOrWhiteSpace(current))
		{
			result.Add(current);
		}

		return result;
	}
}
