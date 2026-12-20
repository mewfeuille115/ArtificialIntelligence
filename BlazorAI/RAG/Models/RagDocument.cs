using Azure.Search.Documents.Indexes;

namespace BlazorAI.RAG.Models;

public class RagDocument
{
	[SimpleField(IsKey = true, IsFilterable = true)]
	public string Id { get; set; } = null!;

	[SearchableField(IsFilterable = true)]
	public string DocumentTitle { get; set; } = null!;

	[SearchableField]
	public string Text { get; set; } = null!;

	[SimpleField(IsFilterable = true)]
	public int FragmentNumber { get; set; }

	[VectorSearchField(VectorSearchDimensions = 768, VectorSearchProfileName = "vector-profile")]
	public float[] Embedding { get; set; } = null!;
}
