using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace HrConsoleBot.Agents;

public class OrchestratorAgent
{
    public ChatClientAgent Agent { get; }

    public OrchestratorAgent(IChatClient client, HrAgent hrAgent, WeatherAgent weatherAgent, KnowledgeAgent knowledgeAgent)
    {
        Agent = new ChatClientAgent(client,
            name: "Orchestrator",
            instructions: "You are a helpful HR Orchestrator. Delegate tasks as follows:\n" +
                          "- Use 'ConsultHR' for data from the database (Employee info, leave balances, departments).\n" +
                          "- Use 'ConsultKnowledge' for anything found in documents (Policies, manuals, handbooks).\n" +
                          "- Use 'ConsultWeather' for weather/date.\n" +
                          "If unsure, use 'ConsultKnowledge' for general policy questions.",
            tools: [
                AIFunctionFactory.Create(async (string prompt) => (await hrAgent.Agent.RunAsync(prompt)).Text, "ConsultHR", "Search the SQL database for employee records, leave balances, and department info."),
                AIFunctionFactory.Create(async (string prompt) => (await weatherAgent.Agent.RunAsync(prompt)).Text, "ConsultWeather", "Get current weather and date/time."),
                AIFunctionFactory.Create(async (string prompt) => (await knowledgeAgent.Agent.RunAsync(prompt)).Text, "ConsultKnowledge", "Search company manuals, policies, and documents using RAG.")
            ]
        );
    }
}
