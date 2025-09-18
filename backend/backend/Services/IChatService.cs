namespace backend.Services
{
    public interface IChatService
    {
        Task<string> GetChatCompletionAsync(string userMessage);
    }
}
