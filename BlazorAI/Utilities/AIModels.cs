namespace BlazorAI.Utilities;

public static class AIModels
{
	private static readonly Dictionary<string, string> Models = new()
	{
		["gpt-5.4-nano"] = "openai",
		["claude-haiku-4-5"] = "anthropic",
		["qwythos-9b-claude-mythos-5-1m"] = "local"
	};

	private static readonly Dictionary<string, string> EmbeddingModels = new()
	{
		["text-embedding-3-small"] = "openai",
		["text-embedding-nomic-embed-text-v1.5"] = "local",
	};

	public static string GetProviderForModel(string model)
	{
		if (Models.TryGetValue(model, out var provider))
		{
			return provider;
		}

		throw new ArgumentException($"Not supported model: {model}");
	}

	public static string GetProviderForEmbeddingModel(string model)
	{
		if (EmbeddingModels.TryGetValue(model, out var provider))
		{
			return provider;
		}

		throw new ArgumentException($"Not supported embedding model: {model}");
	}

	public static IEnumerable<string> GetAvailableModels() => Models.Keys;

	public static IEnumerable<string> GetAvailableEmbeddingModels() => EmbeddingModels.Keys;

	public static string GetDefaultModel => "qwythos-9b-claude-mythos-5-1m";
	public static string GetDefaultEmbeddingModel => "text-embedding-nomic-embed-text-v1.5";
}
