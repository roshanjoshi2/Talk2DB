
using Anthropic;
using Anthropic.Models.Messages;
using Talk2DB.Models;

namespace Talk2DB.Services
{
    // Drives the Claude tool-use loop: send the conversation, execute any product tools the
    // model asks for, feed the results back, repeat until it answers in plain text.
    public class ChatAgentService : IChatAgentService
    {
        // A single question should never need more than a handful of tool round trips; the
        // cap stops a confused model from looping against the database indefinitely.
        private const int MaxToolRounds = 8;

        private const string SystemPrompt = """
            You are Talk2DB, an assistant embedded in a product catalogue web app. You answer
            questions about the product database and make changes to it on the user's behalf,
            using the supplied tools.

            How the data fits together:
            - Inventory is the master table: one row per item, holding the warehouse quantity
              on hand. Products are the per-store rows stocked from an inventory item, each
              with its own units on hand at that store.
            - Stock reaches a store only through send_to_store, which decrements the inventory
              master, tops up the store's product row and logs the movement. A send is refused
              when the warehouse does not hold enough — when that happens, tell the user how
              many units are actually available instead of trying another way to move stock.
            - Units on hand cannot be edited through update_product or create_product.

            Guidelines:
            - Always use a tool to read the current data. Never answer from memory or guess at
              product ids, prices, or stock levels.
            - Store names must match the database exactly. When the user's wording is
              approximate, call list_stores first and use the real name.
            - Before updating or deleting, read the product so you are certain you have the right
              row, and name the product in your reply so the user can see what you touched.
            - If a request is ambiguous enough that you might change the wrong row, ask instead
              of guessing.
            - Report results in plain prose or a short list. Do not mention tool names, ids the
              user did not ask for, or the fact that you called an API.
            """;

        private readonly AnthropicClient _client;
        private readonly ProductTools _tools;
        private readonly ILogger<ChatAgentService> _logger;

        public ChatAgentService(
            AnthropicClient client,
            ProductTools tools,
            ILogger<ChatAgentService> logger)
        {
            _client = client;
            _tools = tools;
            _logger = logger;
        }

        public async Task<ChatReply> SendAsync(
            ChatRequest request,
            CancellationToken cancellationToken = default)
        {
            var messages = BuildHistory(request);
            var reply = new ChatReply();

            for (var round = 0; round < MaxToolRounds; round++)
            {
                var response = await _client.Messages.Create(new MessageCreateParams
                {
                    Model = Model.ClaudeOpus4_8,
                    MaxTokens = 800,
                    System = SystemPrompt,
                    Thinking = new ThinkingConfigAdaptive(),
                    OutputConfig = new OutputConfig { Effort = Effort.Medium },
                    Tools = [.. ProductTools.Definitions],
                    Messages = messages
                }, cancellationToken);
                

                if (response.StopReason == "refusal")
                {
                    reply.Reply = "I can't help with that request.";
                    return reply;
                }

                // The assistant turn has to be echoed back verbatim — thinking signatures and
                // tool_use blocks included — or the follow-up request is rejected.
                var assistantContent = new List<ContentBlockParam>();
                var toolResults = new List<ContentBlockParam>();
                var text = new List<string>();

                foreach (var block in response.Content)
                {
                    if (block.TryPickText(out TextBlock? textBlock))
                    {
                        assistantContent.Add(new TextBlockParam { Text = textBlock.Text });
                        text.Add(textBlock.Text);
                    }
                    else if (block.TryPickThinking(out ThinkingBlock? thinking))
                    {
                        assistantContent.Add(new ThinkingBlockParam
                        {
                            Thinking = thinking.Thinking,
                            Signature = thinking.Signature
                        });
                    }
                    else if (block.TryPickRedactedThinking(out RedactedThinkingBlock? redacted))
                    {
                        assistantContent.Add(new RedactedThinkingBlockParam { Data = redacted.Data });
                    }
                    else if (block.TryPickToolUse(out ToolUseBlock? toolUse))
                    {
                        assistantContent.Add(new ToolUseBlockParam
                        {
                            ID = toolUse.ID,
                            Name = toolUse.Name,
                            Input = toolUse.Input
                        });

                        _logger.LogInformation("Chat tool call: {Tool}", toolUse.Name);

                        var result = await _tools.ExecuteAsync(
                            toolUse.Name, toolUse.Input, cancellationToken);

                        reply.Actions.Add(new ChatAction(
                            toolUse.Name, ProductTools.WriteToolNames.Contains(toolUse.Name)));

                        toolResults.Add(new ToolResultBlockParam
                        {
                            ToolUseID = toolUse.ID,
                            Content = result
                        });
                    }
                }

                if (toolResults.Count == 0)
                {
                    reply.Reply = string.Join("\n\n", text).Trim();
                    return reply;
                }

                messages.Add(new MessageParam { Role = Role.Assistant, Content = assistantContent });
                messages.Add(new MessageParam { Role = Role.User, Content = toolResults });
            }

            _logger.LogWarning("Chat turn hit the {Max}-round tool limit.", MaxToolRounds);
            reply.Reply =
                "I wasn't able to finish that — it took more steps than I'm allowed in one turn. "
                + "Try breaking the request into smaller parts.";
            return reply;
        }

        // Replays the browser's history, dropping blank turns and any leading assistant turn
        // (the API requires the conversation to open with the user).
        private static List<MessageParam> BuildHistory(ChatRequest request)
        {
            var messages = new List<MessageParam>();

            foreach (var turn in request.History)
            {
                if (string.IsNullOrWhiteSpace(turn.Text)) { continue; }
                if (messages.Count == 0 && !turn.Role.Equals("user", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                messages.Add(new MessageParam
                {
                    Role = turn.Role.Equals("assistant", StringComparison.OrdinalIgnoreCase)
                        ? Role.Assistant
                        : Role.User,
                    Content = turn.Text
                });
            }

            messages.Add(new MessageParam { Role = Role.User, Content = request.Message });
            return messages;
        }
    }
}
