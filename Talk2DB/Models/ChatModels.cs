using System.ComponentModel.DataAnnotations;

namespace Talk2DB.Models
{
    // One earlier turn of the conversation, replayed by the browser on every request —
    // the Messages API is stateless, so the client owns the history.
    public class ChatTurn
    {
        // "user" or "assistant".
        public string Role { get; set; } = "user";

        public string Text { get; set; } = string.Empty;
    }

    public class ChatRequest
    {
        [Required]
        [StringLength(4000)]
        public string Message { get; set; } = string.Empty;

        public List<ChatTurn> History { get; set; } = [];
    }

    // A tool call Claude made while answering, surfaced so the UI can show what happened.
    public record ChatAction(string Tool, bool ChangedData);

    public class ChatReply
    {
        public string Reply { get; set; } = string.Empty;

        public List<ChatAction> Actions { get; set; } = [];

        // True when at least one action wrote to the database, so the caller knows any
        // product list it is showing is now stale.
        public bool DataChanged => Actions.Any(action => action.ChangedData);
    }
}
