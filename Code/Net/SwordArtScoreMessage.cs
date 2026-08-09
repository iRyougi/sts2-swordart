using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Multiplayer.Transport;

namespace sts2swordart.Net;

/// <summary>
/// 结算时广播自己的锻刀成绩。每个客户端只统计自己，靠这条消息拼出完整排行榜。
/// 分数在发送前已经取整，避免各端小数舍入不一致。
/// </summary>
public sealed class SwordArtScoreMessage : INetMessage, IPacketSerializable
{
    public bool ShouldBroadcast => true;

    public NetTransferMode Mode => NetTransferMode.Reliable;

    public LogLevel LogLevel => LogLevel.Debug;

    /// <summary>连接尚未就绪时先缓冲，别把成绩丢了。</summary>
    public bool ShouldBuffer => true;

    /// <summary>发送者的 NetId。不依赖传输层给的 sender id，自己带着更可靠。</summary>
    public ulong NetId { get; set; }

    /// <summary>玩家显示名。</summary>
    public string PlayerName { get; set; } = string.Empty;

    public int Total { get; set; }

    public int BestForge { get; set; }

    public int BestHit { get; set; }

    public int CombatCount { get; set; }

    public void Serialize(PacketWriter writer)
    {
        writer.WriteULong(NetId);
        writer.WriteString(PlayerName);
        writer.WriteInt(Total);
        writer.WriteInt(BestForge);
        writer.WriteInt(BestHit);
        writer.WriteInt(CombatCount);
    }

    public void Deserialize(PacketReader reader)
    {
        NetId = reader.ReadULong();
        PlayerName = reader.ReadString();
        Total = reader.ReadInt();
        BestForge = reader.ReadInt();
        BestHit = reader.ReadInt();
        CombatCount = reader.ReadInt();
    }
}
