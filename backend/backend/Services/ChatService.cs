using Azure;
using Azure.AI.OpenAI;
using Azure.AI.OpenAI.Chat;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenAI.Chat;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace backend.Services
{
    public class ChatService : IChatService
    {
        private readonly AzureOpenAIClient _azureClient;
        private readonly string _deploymentName;
        private readonly ILogger<ChatService> _logger;
        private readonly IConfiguration _configuration;

        public ChatService(IConfiguration configuration, ILogger<ChatService> logger)
        {
            _logger = logger;
            _configuration = configuration;

            try
            {
                var endpoint = configuration["AzureOpenAI:Endpoint"];
                var apiKey = configuration["AzureOpenAI:ApiKey"];
                _deploymentName = configuration["AzureOpenAI:DeploymentName"] ?? "traveldesk-chat-model";

                _logger.LogInformation("Initializing ChatService with Azure OpenAI and data sources");
                _azureClient = new AzureOpenAIClient(new Uri(endpoint), new AzureKeyCredential(apiKey));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to initialize ChatService");
                throw;
            }
        }

        public async Task<string> GetChatCompletionAsync(string userMessage)
        {
            try
            {
                _logger.LogDebug("Processing chat completion with data sources for message: {Length} chars", userMessage.Length);

                // Get chat client
                ChatClient chatClient = _azureClient.GetChatClient(_deploymentName);

                // Enhanced system message for TravelDesk with document context
                var systemMessage = new SystemChatMessage(
                    @"You are a helpful TravelDesk Assistant with access to company travel documents and policies. 
                    Use the provided document context to answer questions about:
                    - Travel platform features and capabilities
                    - User roles and responsibilities (Employee, Manager, Travel Admin, Admin)
                    - Travel booking procedures and policies
                    - How to use different parts of the travel system
                    - Company travel guidelines and processes

                    Always provide accurate information based on the available documents. 
                    If you cannot find specific information in the documents, let the user know and provide general travel assistance.
                    Keep responses helpful and concise."
                );

                var userChatMessage = new UserChatMessage(userMessage);

                // Configure chat completion with enhanced options
                var chatCompletionOptions = new ChatCompletionOptions()
                {
                    Temperature = 0.3f,  // Lower temperature for more factual responses
                    MaxOutputTokenCount = 800,
                    FrequencyPenalty = 0.1f,
                    PresencePenalty = 0.1f
                };

                // Add data sources configuration for "on your data"
                var dataSources = new List<ChatDataSource>();

                // Add Azure Search data source
                var searchConfig = _configuration.GetSection("AzureSearch");
                if (!string.IsNullOrEmpty(searchConfig["Endpoint"]) && !string.IsNullOrEmpty(searchConfig["IndexName"]))
                {
                    var searchDataSource = new AzureSearchChatDataSource()
                    {
                        Endpoint = new Uri(searchConfig["Endpoint"]),
                        IndexName = searchConfig["IndexName"],
                        Authentication = DataSourceAuthentication.FromApiKey(searchConfig["ApiKey"])
                    };

                    // Configure search parameters
                    searchDataSource.QueryType = DataSourceQueryType.Simple;
                    searchDataSource.TopNDocuments = 5;
                    searchDataSource.InScope = true;

                    dataSources.Add(searchDataSource);
                    _logger.LogDebug("Added Azure Search data source: {IndexName}", searchConfig["IndexName"]);
                }

                // Create chat completion request with data sources
                var chatCompletionRequest = new ChatCompletionOptions()
                {
                    Temperature = chatCompletionOptions.Temperature,
                    MaxOutputTokenCount = chatCompletionOptions.MaxOutputTokenCount,
                    FrequencyPenalty = chatCompletionOptions.FrequencyPenalty,
                    PresencePenalty = chatCompletionOptions.PresencePenalty
                };

                // Add data sources to the options
                foreach (var dataSource in dataSources)
                {
                    chatCompletionRequest.AddDataSource(dataSource);
                }

                _logger.LogDebug("Sending request to Azure OpenAI with {DataSourceCount} data sources", dataSources.Count);

                // Call Azure OpenAI with data sources
                ChatCompletion completion = await chatClient.CompleteChatAsync(
                    [systemMessage, userChatMessage],
                    chatCompletionRequest
                );

                var response = completion.Content[0].Text;

                _logger.LogInformation("Successfully generated response with data sources. Length: {Length}", response.Length);

                return response;
            }
            catch (RequestFailedException ex)
            {
                _logger.LogError(ex, "Azure OpenAI request failed: {Status} - {Message}", ex.Status, ex.Message);
                return HandleApiError(ex.Status);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error in chat completion");
                return "I'm experiencing technical difficulties. Please try again in a moment.";
            }
        }

        private string HandleApiError(int statusCode)
        {
            return statusCode switch
            {
                400 => "I couldn't process your request. Please try rephrasing your question.",
                401 => "I'm experiencing authentication issues. Please try again later.",
                429 => "I'm currently busy. Please try again in a moment.",
                500 => "I'm having technical difficulties. Please try again later.",
                _ => "I'm having trouble connecting. Please try again."
            };
        }
    }
}