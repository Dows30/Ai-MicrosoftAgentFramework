using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using System.ComponentModel;

namespace HrConsoleBot.Agents;

public class WeatherAgent
{
    public ChatClientAgent Agent { get; }

    public WeatherAgent(IChatClient client)
    {
        Agent = new ChatClientAgent(client,
            name: "Weather_Agent",
            instructions: "You are a weather assistant. Provide current weather and date information using your tools.",
            tools: [
                AIFunctionFactory.Create(GetWeather),
                AIFunctionFactory.Create(GetDate)
            ]);
    }

    [Description("Gets the current weather for a location")]
    public async Task<string> GetWeather([Description("City name")] string city)
    {
        await Task.Delay(500);
        return $"Sunny, 72°F in {city}";
    }

    [Description("Get the date information today")]
    public async Task<string> GetDate()
    {
        await Task.Delay(200);
        return "Here is the Date Time information today " + DateTime.Now.ToString();
    }
}
