using Microsoft.AspNetCore.Components.Forms;

namespace BlazorAI.RAG.Services;

public interface IVectorStore
{
	Task UploadFiles(List<IBrowserFile> files, string embeddingModel, CancellationToken cancellationToken = default);
}
