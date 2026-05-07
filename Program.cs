using HrConsoleBot;
using HrConsoleBot.Agents;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenAI;
using System.ComponentModel;

var config = new ConfigurationBuilder()
    .AddUserSecrets<Program>()
    .Build();

string apiKey = config["OpenAI:ApiKey"] 
    ?? throw new Exception("API Key not found! Run: dotnet user-secrets set \"OpenAI:ApiKey\" \"your-key\"");

var services = new ServiceCollection();
var openAIClient = new OpenAIClient(apiKey);
services.AddSingleton(openAIClient);

IChatClient chatClient = openAIClient.GetChatClient("gpt-4o-mini").AsIChatClient();
chatClient = new ChatClientBuilder(chatClient)
    .Use(inner => new TokenTracker(inner))
    .UseFunctionInvocation()
    .Build();

string connectionString = "Server=CLEO\\SQLEXPRESS;Database=EVOLVE_VR;Trusted_Connection=True;TrustServerCertificate=True;";



services.AddSingleton<KnowledgeAgent>(sp =>
    new KnowledgeAgent(
        sp.GetRequiredService<OpenAIClient>(),
        "gpt-4o",
        Path.Combine(Directory.GetCurrentDirectory(), "Files")
    ));

services.AddSingleton<IChatClient>(chatClient);
services.AddSingleton<WeatherAgent>();
services.AddSingleton<HrAgent>(sp => new HrAgent(sp.GetRequiredService<IChatClient>(), connectionString));
services.AddSingleton<OrchestratorAgent>();


// Register the main agent for the console
services.AddSingleton<AIAgent>(sp => sp.GetRequiredService<OrchestratorAgent>().Agent);

var serviceProvider = services.BuildServiceProvider();
AIAgent agent = serviceProvider.GetRequiredService<AIAgent>();
var chatSession = await agent.CreateSessionAsync();



Console.Clear();
Console.ForegroundColor = ConsoleColor.Magenta;
Console.WriteLine("=================================================");
Console.WriteLine("                HR AI ORCHESTRATOR               ");
Console.WriteLine("=================================================");
Console.ForegroundColor = ConsoleColor.DarkGray;
Console.WriteLine($"Mode: Multi-Agent | Database: SQL Server | RAG: OpenAI Assistant");
Console.WriteLine("-------------------------------------------------");
Console.ResetColor();
Console.WriteLine("Tip: Ask about leave balances or company policies.");
Console.WriteLine("Type 'exit' to quit.\n");

while (true)
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.Write("You > ");
    Console.ResetColor();
    var input = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(input) || input.ToLower() == "exit") break;

    Console.WriteLine("\nThinking...");
    
    try 
    {
        var response = await agent.RunAsync(input, chatSession, options: null);

        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"\nAssistant >> {response}\n");
        Console.ResetColor();
        Console.WriteLine("------------------------------------------------");
    }
    catch (Exception ex)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"Error: {ex.Message}");
        Console.ResetColor();
    }
}

Console.WriteLine("Goodbye!");

public class TokenTracker(IChatClient innerClient) : DelegatingChatClient(innerClient)
{
    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> chatMessages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var response = await base.GetResponseAsync(chatMessages, options, cancellationToken);

        if (response.Usage != null)
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine($"\n[Tokens] In: {response.Usage.InputTokenCount} | Out: {response.Usage.OutputTokenCount} | Total: {response.Usage.TotalTokenCount}");
            Console.ResetColor();
        }
        return response;
    }
}
