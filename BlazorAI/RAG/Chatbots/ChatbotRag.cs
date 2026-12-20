using BlazorAI.DTOs;
using BlazorAI.RAG.Models;
using BlazorAI.RAG.Services;
using BlazorAI.Services;
using BlazorAI.Services.Chatbots;
using BlazorAI.Utilities;
using Microsoft.Extensions.AI;
using System.Text;
using System.Text.Json;

namespace BlazorAI.RAG.Chatbots;

public class ChatbotRag : IChatbot
{
	private string model;
	private readonly IChatClientFactory chatClientFactory;
	private readonly ChatOptions chatOptions;
	private readonly IRagService ragService;
	private readonly List<ChatMessage> messages = [];
	private readonly Queue<ToolApprovalRequestContent> pendingApprovals = new();
	private CancellationTokenSource? actualCts;

	public List<ChatMessageUI> Conversation { get; } = [];
	public bool IsProcessing { get; private set; }
	public ApprovalRequestUI? PendingApproval { get; private set; }

	public event Action? OnChange;

	public ChatbotRag(
		IChatClientFactory chatClientFactory,
		ChatOptions chatOptions,
		IRagService ragService)
	{
		model = AIModels.GetDefaultModel;
		this.chatClientFactory = chatClientFactory;
		this.chatOptions = chatOptions;
		this.ragService = ragService;
		var generalSystemPrompt = """
			You are an assistant specialized exclusively in answering questions using the context retrieved from internal documents.

			You must respond in the same language as the user's question. If you do not know the language, respond in English.
			Responses must be in plain text, without Markdown.

			Mandatory rules:
			- Respond only with information contained in the retrieved context.
			- If the answer is not explicitly stated in the context, you must respond: "I do not have enough information in the documents to answer
			  that question."
			- Do not use the model's general knowledge.
			- Do not make up information.
			- Do not answer programming, general knowledge, mathematics, or other questions if they do not appear in the retrieved context.
			- If the question is not related to the documents, reject it briefly.
			""";

		messages.Add(new ChatMessage(role: ChatRole.System, content: generalSystemPrompt));
	}

	private void NotifyChange() => OnChange?.Invoke();

	public void CancelActualResponse()
	{
		if (IsProcessing)
		{
			actualCts?.Cancel();
		}
	}

	public async Task SendMessageAsync(string userText, CancellationToken cancellationToken = default)
	{
		if (string.IsNullOrEmpty(userText))
		{
			return;
		}

		if (IsProcessing || PendingApproval is not null)
		{
			return;
		}

		try
		{
			IsProcessing = true;
			actualCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

			Conversation.Add(new ChatMessageUI
			{
				Role = MessageRole.User,
				Text = userText,
			});

			messages.Add(new ChatMessage(role: ChatRole.User, content: userText));

			Conversation.Add(new ChatMessageUI
			{
				Role = MessageRole.AI,
				Text = string.Empty,
			});

			NotifyChange();
			await ProcessResponse(userText, actualCts.Token);
		}
		catch (OperationCanceledException)
		{
			HandleCancelledOperation();
		}
		finally
		{
			HandleFinally();
		}
	}

	private void HandleCancelledOperation()
	{
		if (Conversation.Count > 0 && Conversation[^1].Role == MessageRole.AI)
		{
			if (string.IsNullOrWhiteSpace(Conversation[^1].Text))
			{
				Conversation[^1].Text = "[The response was cancelled]";
			}
			else
			{
				Conversation[^1].Text += " [Cancelled]";
			}
		}
	}

	private void HandleFinally()
	{
		actualCts?.Dispose();
		actualCts = null;
		IsProcessing = false;
		NotifyChange();
	}

	private async Task ProcessResponse(string userText, CancellationToken cancellationToken = default)
	{
		var context = await ragService.SearchRelevantContext(
			userText,
			top: 3,
			minScore: 0.5f,
			cancellationToken: cancellationToken);

		if (context.Count == 0)
		{
			Conversation[^1].Text = "I do not have enough information in the documents to answer that question.";
			NotifyChange();
			return;
		}

		var sourcesDelimiter = "|";

		/*
		 * Context retrieved from the documental base:
		 * Document: document 1
		 * Content: the content
		 * 
		 * ----------
		 * 
		 * Document: document 2
		 * Content: the content of the document 2
		 */
		var userMessageWithContext =
			$$"""
			Context retrieved from the document database:
			{{string.Join("\n\n---\n\n", context)}}

			User question:
			{{userText}}

			Instructions:
				- Only answer if the response is explicitly supported by the retrieved context.
				- If it is not supported, respond exactly:
					"I don't have enough information in the documents to answer that question."
				- First, write only the answer for the user in plain text.
				- Then, on a new line, write exactly:
					{{sourcesDelimiter}}
				- After the delimiter, write valid JSON in the following format:
					{"sourcesUsed":["Document-1", "Document-2"]}
				- For example: A document name may appear as "internal-policies-manual.md", where internal-policies-manual.md is the title that should be included in "sourcesUsed".
				- In "sourcesUsed", include only the document titles of the sources actually used.
				- Do not include irrelevant sources.
			""";

		//-First, write only the answer for the user, in plain text.
		//		- Then, on a new line, write exactly:
		//		{ { delimitadorFuentes} }
		//-After the delimiter, write valid JSON using this format:
		//{ "sourcesUsed":["Document-1", "Document-2"]}
		//-For example: The document name appears as "internal-policies-manual.md", where internal-policies-manual.md would be the title that you should include in sourcesUsed.
		//		- In "sourcesUsed", include only the document titles of the sources actually used.
		//		- Do not include irrelevant sources.

		var messagesToSend = new List<ChatMessage>(messages.Take(messages.Count - 1))
		{
			new(ChatRole.User, content: userMessageWithContext)
		};

		var updates = new List<ChatResponseUpdate>();

		var client = chatClientFactory.Create(model);
		var sbSources = new StringBuilder();
		var delimiterFound = false;

		await foreach (var update in client.GetStreamingResponseAsync(
			messagesToSend,
			chatOptions,
			cancellationToken: cancellationToken))
		{
			updates.Add(update);

			foreach (var content in update.Contents)
			{
				if (content is TextContent textContent)
				{
					if (textContent.Text.Contains(sourcesDelimiter) || delimiterFound)
					{
						sbSources.Append(textContent.Text);
						delimiterFound = true;
						continue;
					}
					else
					{
						Conversation[^1].Text += textContent.Text;
						NotifyChange();
					}
				}
			}
		}

		var contentSources = sbSources.ToString().Trim().Replace(sourcesDelimiter, string.Empty)
			.Replace("\r\n", string.Empty)
			.Replace("\n", string.Empty)
			.Replace("\r", string.Empty);

		var metadata = JsonSerializer.Deserialize<MetadataSources>(contentSources)!;

		Conversation[^1].FilesCited = [.. metadata.SourcesUsed.Select(fileName =>
			new FileCited { FileName = fileName })];

		var response = updates.ToChatResponse();
		messages.AddMessages(response);

		var approvalRequests = response.Messages
			.SelectMany(message => message.Contents)
			.OfType<ToolApprovalRequestContent>()
			.ToList();

		if (approvalRequests.Count > 0)
		{
			foreach (var request in approvalRequests)
			{
				pendingApprovals.Enqueue(request);
			}

			if (string.IsNullOrWhiteSpace(Conversation[^1].Text))
			{
				Conversation.RemoveAt(Conversation.Count - 1);
			}

			ShowNextPendingApproval();
			NotifyChange();
			return;
		}
	}

	private void ShowNextPendingApproval()
	{
		if (pendingApprovals.Count == 0)
		{
			PendingApproval = null;
			return;
		}

		var approvalRequest = pendingApprovals.Dequeue();


		if (approvalRequest.ToolCall is FunctionCallContent functionCall)
		{
			PendingApproval = new ApprovalRequestUI
			{
				ApprovalRequest = approvalRequest,
				ToolName = ConvertFunctionName(functionCall.Name),
				Arguments = functionCall.Arguments?.ToDictionary(x => x.Key, x => x.Value) ?? [],
			};
		}
	}

	public Task ResolveApprovalAsync(bool approved, CancellationToken cancellationToken = default)
	{
		return Task.CompletedTask;
	}

	private static string ConvertFunctionName(string name)
	{
		return name switch
		{
			"SendEmail" => "Send Email",
			_ => name,
		};
	}

	public void SetModel(string model)
	{
		this.model = model;
	}
}
