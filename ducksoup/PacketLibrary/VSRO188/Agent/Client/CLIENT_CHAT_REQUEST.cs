using System.Text;
using PacketLibrary.VSRO188.Agent.Enums.Chat;
using SilkroadSecurityAPI.Message;

namespace PacketLibrary.VSRO188.Agent.Client;

// https://github.com/DummkopfOfHachtenduden/SilkroadDoc/wiki/AGENT_CHAT
public class CLIENT_CHAT_REQUEST : Packet
{
    public byte ChatIndex; // 1   byte    chatIndex

    public ChatType ChatType; // 1   byte    chatType
    public string Message; // 2   ushort  message.Length //     *   string  message
    public string? Receiver; //2   ushort  reciver.Length //    *   string  reciver

    public CLIENT_CHAT_REQUEST() : base(0x7025)
    {
    }

    public override PacketDirection FromDirection => PacketDirection.Client;
    public override PacketDirection ToDirection => PacketDirection.Server;

    public override Task Read()
    {
        // The network pipeline supplies a read-only packet. Generic TryRead silently returns
        // partial/default data on truncation, so this typed variable-length request must check
        // its exact framing before a plugin may authorize or rebuild it. No opcode/ABI change.
        Receiver = null;
        Message = string.Empty;
        if (RemainingRead() < 2)
        {
            ResultType = PacketResultType.Disconnect;
            return Task.CompletedTask;
        }
        TryRead(out ChatType);
        TryRead(out ChatIndex);
        if ((ChatType == ChatType.PM && !TryReadChatText(out Receiver))
            || !TryReadChatText(out Message) || RemainingRead() != 0)
            ResultType = PacketResultType.Disconnect;
        return Task.CompletedTask;
    }

    private bool TryReadChatText(out string value)
    {
        value = string.Empty;
        if (RemainingRead() < 2) return false;
        TryRead(out ushort length);
        if (length > RemainingRead()) return false;
        TryRead(out value, length, Encoding.Latin1);
        return true;
    }

    public override async Task<Packet> Build()
    {
        Reset();

        TryWrite(ChatType);
        TryWrite(ChatIndex);
        if (ChatType == ChatType.PM) TryWrite(Receiver);
        TryWrite(Message);
        return this;
    }

    public static Packet of(ChatType chatType, byte chatIndex, string receiver, string message)
    {
        return new CLIENT_CHAT_REQUEST
        {
            ChatType = chatType,
            ChatIndex = chatIndex,
            Receiver = receiver,
            Message = message
        };
    }

    public static Packet of(ChatType chatType, byte chatIndex, string message)
    {
        return new CLIENT_CHAT_REQUEST
        {
            ChatType = chatType,
            ChatIndex = chatIndex,
            Message = message
        };
    }
}
