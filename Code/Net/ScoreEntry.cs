namespace sts2swordart.Net;

/// <summary>排行榜上的一行。分数已取整。</summary>
public sealed record ScoreEntry(
    ulong NetId,
    string PlayerName,
    int Total,
    int BestForge,
    int BestHit,
    int CombatCount,
    bool IsLocal);
