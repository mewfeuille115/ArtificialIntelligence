namespace BlazorAI.RAG.Services;

public interface IMarkdownRepository
{
	Task<string?> GetContentByFileName(string fileName);
}
