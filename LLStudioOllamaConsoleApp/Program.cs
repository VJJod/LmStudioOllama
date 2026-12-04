using Microsoft.Extensions.Configuration;
using Microsoft.SemanticKernel.Connectors.Ollama;
using OllamaSharp;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.Configuration.EnvironmentVariables;
using Microsoft.Extensions.Configuration.UserSecrets;
using System.IO;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using OllamaSharp.Models;
using System.Net;

namespace LLStudioOllamaConsoleApp
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
        

            //Build and get configuration from appsettings.json, enviornment variables and user secrets
            IConfiguration config = new ConfigurationBuilder()
               .SetBasePath(Directory.GetCurrentDirectory())
               .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
               .AddEnvironmentVariables()
               .AddUserSecrets<Program>()
               .Build();

            //++@ for ollama

            ////get the endpoint and model id
            //var ollamaConfig = config.GetSection("ollama");
            //string ollamaendpoint = ollamaConfig["endpoint"];
            //string ollamamodelId = ollamaConfig["modelid"];

            //var chatCompletionService = new OllamaApiClient(ollamaendpoint, ollamamodelId).AsChatCompletionService();
            //--@ for ollama

#pragma warning disable SKEXP0010
            OpenAIChatCompletionService chatCompletionService = new(config["LMStudio:modelId"], new Uri(config["LMStudio:endpoint"]));
#pragma warning restore SKEXP0010

            //create a chat history
            var history = new ChatHistory();

           
           

            //Ollama Prompt Execution setting
            OllamaPromptExecutionSettings settings = new()
            {
                Temperature = .3f
            };

            //Open API Prompt Execution setting
            //OpenAIPromptExecutionSettings settings = new()
            //{
            //    ChatSystemPrompt = "You are a friendly AI Assistant that answers in friendly manner",
            //    Temperature = .3,
            //    MaxTokens = 1000
            //};

            var reducer = new ChatHistoryTruncationReducer(targetCount: 10);
            // var reducer = new ChatHistorySummarizationReducer(chatCompletionService, 2, 2);

            while (true)
            {

                //get input from user 
                Console.Write("\nEnter you prompt: ");
                var prompt = Console.ReadLine();

                //Exit if prompt is null or empty
                if (string.IsNullOrEmpty(prompt))
                {
                    break;
                }

                string fullMessage = string.Empty;
                OpenAI.Chat.ChatTokenUsage usage = null;
                history.AddUserMessage(prompt);

                //get response from  chat completion service
                //var response = await chatCompletionService.GetChatMessageContentAsync(prompt, settings);
                await foreach (StreamingChatMessageContent responseChunk in chatCompletionService.GetStreamingChatMessageContentsAsync(prompt, settings))
                {
                    //print response to console
                    Console.Write(responseChunk.Content);
                    fullMessage += responseChunk.Content;
                    usage = ((OpenAI.Chat.StreamingChatCompletionUpdate)responseChunk.InnerContent).Usage;

                }



                //add response to chat history
                history.AddAssistantMessage(fullMessage);

                Console.Write($"\n\tInput Tokens: \t{usage?.InputTokenCount}");
                Console.Write($"\n\tOitput Tokens: \t{usage?.OutputTokenCount}");
                Console.Write($"\n\tTotal Tokens: \t{usage?.TotalTokenCount}");

                var reducerMessages = await reducer.ReduceAsync(history);
                if (reducerMessages != null)
                {
                    history = new(reducerMessages);
                };

            }
        }
    }
}
