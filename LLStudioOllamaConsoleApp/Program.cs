using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace LLStudioOllamaConsoleApp
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            var modeild = "";
            var endpoint = "";
            var apikey = "";

            var builder = Kernel.CreateBuilder();
            builder.AddAzureOpenAIChatCompletion(modeild, endpoint, apikey);

            Kernel kernel = builder.Build();
            //create a chat history
            var history = new ChatHistory();


            var chatCompletionService = kernel.GetRequiredService<IChatCompletionService>();

            OpenAIPromptExecutionSettings settings = new()
            {
                ChatSystemPrompt = "You are a friendly AI Assistant that answers in friendly manner",
                Temperature = .3,
                MaxTokens = 1000
            };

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
