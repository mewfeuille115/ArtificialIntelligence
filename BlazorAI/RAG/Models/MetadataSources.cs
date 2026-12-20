using System.Text.Json.Serialization;

namespace BlazorAI.RAG.Models;

public class MetadataSources
{
	[JsonPropertyName("sourcesUsed")]
	public List<string> SourcesUsed { get; set; } = [];
}
