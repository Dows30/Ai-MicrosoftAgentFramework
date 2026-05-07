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
var openAIClient = new OpenAIClient(apiKey);
services.AddChatClient(openAIClient.GetChatClient("gpt-4o-mini").AsIChatClient())
        .UseFunctionInvocation();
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




services.AddSingleton(sp => 
{
    var chatClient = sp.GetRequiredService<IChatClient>();
    var hrTools = sp.GetRequiredService<LocalHrTools>();


    return new ChatClientAgent(chatClient, 
        name: "HR",
        instructions: "You select the tools depending on the user intent.",

        tools: [
            AIFunctionFactory.Create(hrTools.GetLeaveRecords),
            AIFunctionFactory.Create(hrTools.GetLeaveBalance),
            AIFunctionFactory.Create(GetWeather),
            AIFunctionFactory.Create(GetDate)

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


static void PrintTokenUsage(UsageDetails? usage)
{
    Console.ForegroundColor = ConsoleColor.DarkGray;

    if (usage is null)
    {
        Console.WriteLine("Tokens: unavailable");
    }
    else
    {
        Console.WriteLine($"Tokens: input={FormatTokenCount(usage.InputTokenCount)}, output={FormatTokenCount(usage.OutputTokenCount)}, total={FormatTokenCount(usage.TotalTokenCount)}");
    }

    Console.ResetColor();
}

static string FormatTokenCount(long? tokenCount) => tokenCount?.ToString() ?? "n/a";