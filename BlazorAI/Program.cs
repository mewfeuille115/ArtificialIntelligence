using BlazorAI.Components;
using BlazorAI.Data;
using BlazorAI.RAG.Chatbots;
using BlazorAI.RAG.Services;
using BlazorAI.Services;
using BlazorAI.Services.Chatbots;
using BlazorAI.Utilities;
using CommunityToolkit.VectorData.InMemory;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
	.AddInteractiveServerComponents();

builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
	options.UseSqlite("Data Source=mydb.db"));

builder.Services.AddScoped<IPersonsService, PersonsService>();
builder.Services.AddKeyedScoped<IChatbot, Chatbot>("chat");
builder.Services.AddKeyedScoped<IChatbot, ChatbotRag>("chat-rag");

builder.Services.AddSingleton<DocumentsInMemoryService>();
#pragma warning disable S125
//builder.Services.AddSingleton<IRagService, RagInMemoryService>();
builder.Services.AddSingleton<IRagService, AzureSearchRagService>();
#pragma warning restore S125
builder.Services.AddSingleton<InMemoryVectorStore>();

builder.Services.AddTransient<IMarkdownRepository, LocalMarkdownRepository>();

builder.Services.AddSingleton<RagIndexAzureSearchService>();
builder.Services.AddScoped<IVectorStore, VectorStoreClientAzureSearch>();

builder.Services.AddSingleton<IEmbeddingClientFactory, EmbeddingClientFactory>();

builder.Services.AddTransient<IWeatherService, OpenWeatherService>();
builder.Services.AddTransient<EvaluateConditionsService>();
builder.Services.AddTransient<FakeGetEmailService>();
builder.Services.AddTransient<FakeSendEmailService>();
builder.Services.AddHttpClient();

builder.Services.AddTransient<IChatClientFactory, ChatClientFactory>();

builder.Services.AddTransient<ChatOptions>(serviceProvider => new ChatOptions
{
	Tools = [.. Tools.GetTools(serviceProvider)],
	Temperature = 0.7f,
	MaxOutputTokens = 5000,
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
	app.UseExceptionHandler("/Error", createScopeForErrors: true);
	// The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
	app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
	.AddInteractiveServerRenderMode();

await app.RunAsync();
