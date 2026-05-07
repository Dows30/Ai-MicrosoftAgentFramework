#pragma warning disable OPENAI001
using OpenAI;
using OpenAI.Files;
using OpenAI.VectorStores;
using OpenAI.Assistants;
using Microsoft.Agents.AI;
using System.Text.Json;
using System.Linq;
using System.IO;
using System.Collections.Generic;

namespace HrConsoleBot.Agents;

public class KnowledgeAgent
{
    private readonly AssistantClient _assistantClient;
    private readonly Assistant _assistant;
    private readonly string _manifestPath;
    private readonly string[] _allowedExtensions = { ".txt", ".pdf", ".docx", ".md", ".csv" };
    public KnowledgeAgentWrapper Agent { get; }

    public KnowledgeAgent(OpenAIClient client, string model, string directoryPath)
    {
        var fileClient = client.GetOpenAIFileClient();
        var vectorClient = client.GetVectorStoreClient();
        _assistantClient = client.GetAssistantClient();
        _manifestPath = Path.Combine(directoryPath, "knowledge_manifest.json");

        var manifest = LoadManifest();

        if (string.IsNullOrEmpty(manifest.VectorStoreId))
        {
            var vs = vectorClient.CreateVectorStore(new VectorStoreCreationOptions { Name = "Knowledge_Base" });
            manifest.VectorStoreId = vs.Value.Id;
        }

        bool changed = false;
        var localFiles = Directory.GetFiles(directoryPath, "*.*")
            .Where(f => _allowedExtensions.Contains(Path.GetExtension(f).ToLower()))
            .ToList();

        // Add New Files
        foreach (var file in localFiles)
        {
            string fileName = Path.GetFileName(file);
            if (!manifest.SyncedFiles.Any(f => f.FileName == fileName))
            {
                Console.WriteLine($"[Knowledge] Uploading new file: {fileName}...");
                var upload = fileClient.UploadFile(file, FileUploadPurpose.Assistants);
                
                vectorClient.AddFileToVectorStore(manifest.VectorStoreId, upload.Value.Id);
                
                manifest.SyncedFiles.Add(new SyncedFile { FileName = fileName, FileId = upload.Value.Id });
                changed = true;
            }
        }

        // Remove Deleted Files
        var toRemove = manifest.SyncedFiles.Where(sf => !localFiles.Any(lf => Path.GetFileName(lf) == sf.FileName)).ToList();
        foreach (var sf in toRemove)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"[Knowledge] Removing deleted file: {sf.FileName}...");
            Console.ResetColor();
            try
            {
                vectorClient.RemoveFileFromVectorStore(manifest.VectorStoreId, sf.FileId);
                fileClient.DeleteFile(sf.FileId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Knowledge] Warning: Could not delete {sf.FileName}: {ex.Message}");
            }
            
            manifest.SyncedFiles.Remove(sf);
            changed = true;
        }

        if (changed || !File.Exists(_manifestPath)) SaveManifest(manifest);

        
        _assistant = _assistantClient.CreateAssistant(model, new AssistantCreationOptions()
        {
            Name = "Knowledge_Expert",
            Instructions = "You are a policy expert. Use the File Search tool to answer questions based on the provided documents.",
            Tools = { new FileSearchToolDefinition() },
            ToolResources = new ToolResources()
            {
                FileSearch = new FileSearchToolResources()
                {
                    VectorStoreIds = { manifest.VectorStoreId }
                }
            }
        });

        this.Agent = new KnowledgeAgentWrapper(_assistantClient, _assistant);
    }

    private KnowledgeManifest LoadManifest()
    {
        if (!File.Exists(_manifestPath)) return new KnowledgeManifest();
        try { return JsonSerializer.Deserialize<KnowledgeManifest>(File.ReadAllText(_manifestPath)) ?? new KnowledgeManifest(); }
        catch { return new KnowledgeManifest(); }
    }

    private void SaveManifest(KnowledgeManifest manifest) => 
        File.WriteAllText(_manifestPath, JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));
}

public class KnowledgeManifest {
    public string VectorStoreId { get; set; } = string.Empty;
    public List<SyncedFile> SyncedFiles { get; set; } = new();
}

public class SyncedFile {
    public string FileName { get; set; } = string.Empty;
    public string FileId { get; set; } = string.Empty;
}

public class KnowledgeAgentWrapper(AssistantClient client, Assistant assistant)
{
    public async Task<AgentResponse> RunAsync(string prompt)
    {
        ThreadCreationOptions threadOptions = new()
        {
            InitialMessages = { new ThreadInitializationMessage(MessageRole.User, [prompt]) }
        };
        AssistantThread thread = await client.CreateThreadAsync(threadOptions);
        ThreadRun run = await client.CreateRunAsync(thread.Id, assistant.Id);

        while (run.Status == RunStatus.Queued || run.Status == RunStatus.InProgress)
        {
            await Task.Delay(500);
            run = await client.GetRunAsync(thread.Id, run.Id);
        }

        string text = "I couldn't find an answer.";
        await foreach (var message in client.GetMessagesAsync(thread.Id))
        {
            if (message.Role == MessageRole.Assistant)
            {
                foreach (var content in message.Content)
                {
                    if (!string.IsNullOrEmpty(content.Text))
                    {
                        text = content.Text;
                        break;
                    }
                }
                break;
            }
        }
        
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine($"[Knowledge] Source used: OpenAI File Search");
        Console.ResetColor();
        
        return new AgentResponse { Text = text };
    }
}

public class AgentResponse
{
    public string Text { get; set; } = string.Empty;
}
