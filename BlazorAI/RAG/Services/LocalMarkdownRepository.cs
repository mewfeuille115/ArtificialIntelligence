namespace BlazorAI.RAG.Services;

public class LocalMarkdownRepository(
		IWebHostEnvironment env
	) : IMarkdownRepository
{
	public async Task<string?> GetContentByFileName(string fileName)
	{
		var fileDirectory = Path.Combine(env.ContentRootPath, "Markdown-Files");
		var fullPath = Path.Combine(fileDirectory, fileName);

		if (!File.Exists(fullPath))
		{
			return null;
		}

		return await File.ReadAllTextAsync(fullPath);
	}
}
