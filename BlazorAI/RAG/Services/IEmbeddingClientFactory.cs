using Microsoft.Extensions.AI;

namespace BlazorAI.RAG.Services;

public interface IEmbeddingClientFactory
{
	IEmbeddingGenerator<string, Embedding<float>> Create(string model);
}
