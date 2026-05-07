using HrConsoleBot;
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
IChatClient openAIClient = new OpenAIClient(apiKey)
    .GetChatClient("gpt-4o-mini")
    .AsIChatClient();

openAIClient = new ChatClientBuilder(openAIClient)
    .Use(inner => new TokenTracker(inner)) // Your token logger
    .UseFunctionInvocation()               // Your HR tools logic
    .Build();

string connectionString = "Server=CLEO\\SQLEXPRESS;Database=EVOLVE_VR;Trusted_Connection=True;TrustServerCertificate=True;";
services.AddSingleton(new DBHrTools(connectionString));
services.AddSingleton<LocalHrTools>();



[Description("Get the date information today")]
async Task<string> GetDate()
{
    await Task.Delay(200);
    return "Here is the Date Time information today " + DateTime.Now.ToString();
}
[Description("Gets the current weather for a location")]
async Task<string> GetWeather([Description("City name")] string city)
{
   
    await Task.Delay(500);
    return $"Sunny, 72°F in {city}";
}


services.AddSingleton<IChatClient>(openAIClient);



services.AddSingleton(sp => 
{
    var client = sp.GetRequiredService<IChatClient>();
    var hrTools = sp.GetRequiredService<DBHrTools>();

    // Agent 1: HR Specialist
    var hrAgent = new ChatClientAgent(client, 
        name: "HR_Agent",
        instructions: "You are an expert HR assistant. Answer questions about leave balances and employee information using your tools.",
        tools: [
            //AIFunctionFactory.Create(hrTools.GetLeaveRecords),
            AIFunctionFactory.Create(hrTools.GetLeaveBalance),
            AIFunctionFactory.Create(hrTools.GetEmployeeInfo)
        ]);

    // Agent 2: Weather Specialist
    var weatherAgent = new ChatClientAgent(client, 
        name: "Weather_Agent",
        instructions: "You are a weather assistant. Provide current weather and date information using your tools.",
        tools: [
            AIFunctionFactory.Create(GetWeather),
            AIFunctionFactory.Create(GetDate)
        ]);

    // Main Orchestrator Agent (retrieved by the main program)
    return new ChatClientAgent(client, 
        name: "Orchestrator",
        instructions: "You are a helpful assistant. Delegate HR questions to the HR_Agent and weather/date questions to the Weather_Agent using the provided tools.",
        tools: [
            AIFunctionFactory.Create(async (string prompt) => (await hrAgent.RunAsync(prompt)).Text, "ConsultHR", "Use this to handle HR-related inquiries."),
            AIFunctionFactory.Create(async (string prompt) => (await weatherAgent.RunAsync(prompt)).Text, "ConsultWeather", "Use this to handle weather or date related inquiries.")
        ]
    );
});


var serviceProvider = services.BuildServiceProvider();
AIAgent agent = serviceProvider.GetRequiredService<ChatClientAgent>();
var chatSession = await agent.CreateSessionAsync();


Console.Clear();
Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("================================================");
Console.WriteLine("       HR ASSISTANT STANDALONE CONSOLE          ");
Console.WriteLine("================================================");
Console.ResetColor();
Console.WriteLine("Note: Using local mock data (Test with ID: 101)");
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
    // Note: Changed IList to IEnumerable to match the new library version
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
