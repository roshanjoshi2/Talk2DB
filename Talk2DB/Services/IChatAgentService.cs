using Talk2DB.Models;

namespace Talk2DB.Services
{
    public interface IChatAgentService
    {
        // Sends the conversation to Claude, runs whatever product tools it asks for, and
        // returns the assistant's final reply along with a log of the calls that were made.
        Task<ChatReply> SendAsync(ChatRequest request, CancellationToken cancellationToken = default);
    }
}
