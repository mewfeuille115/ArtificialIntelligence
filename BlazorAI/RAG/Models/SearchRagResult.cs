namespace BlazorAI.RAG.Models;

public record SearchRagResult(string DocumentTitle, string Text)
{
	public override string ToString()
	{
		return $"""
            Document: {DocumentTitle},
            Content: {Text}
            """;
	}
}
