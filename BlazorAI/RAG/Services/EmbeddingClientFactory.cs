using BlazorAI.Utilities;
using Microsoft.Extensions.AI;
using OpenAI;
using OpenAI.Embeddings;

namespace BlazorAI.RAG.Services;

public class EmbeddingClientFactory(IConfiguration configuration) : IEmbeddingClientFactory
{
	public IEmbeddingGenerator<string, Embedding<float>> Create(string model)
	{
		var openAIKey = configuration.GetValue<string>("OPENAI_KEY");
		var localKey = "no-required";

		var provider = AIModels.GetProviderForEmbeddingModel(model);

		return provider switch
		{
			"openai" => new EmbeddingClient(model, openAIKey)
				.AsIEmbeddingGenerator(),

			"local" => new OpenAIClient(
					new System.ClientModel.ApiKeyCredential(localKey),
					new OpenAIClientOptions { Endpoint = new Uri("http://localhost:1234/v1") })
				.GetEmbeddingClient(model)
				.AsIEmbeddingGenerator(),

			_ => throw new ArgumentException($"Unknown provider: {provider}"),
		};
	}
}
