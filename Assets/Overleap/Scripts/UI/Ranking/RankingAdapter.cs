using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[System.Serializable]
public struct RankItemUI
{
    public int rank;              // 1..N
    public string userId;
    public string playerName;
    public float timeSec;         // tempo em segundos (desafios) ou distância em metros (Free Run)
    public bool isLocalPlayer;
    public bool isDistanceBased;  // true = metros (Free Run), false = segundos (desafios)
    public Sprite avatar;         // opcional (placeholder se null)
}

public static class RankingAdapter
{
    /// <summary>
    /// Converte Ranking para UI.
    /// </summary>
    /// <param name="isDistanceBased">Se true, ordena por distância (maior primeiro - Free Run). Se false, ordena por tempo (menor primeiro - Desafios).</param>
    public static List<RankItemUI> ToUI(Ranking ranking, string localUserId,
                                        Dictionary<string, Sprite> avatars = null,
                                        bool isDistanceBased = false)
    {
        // ✅ Free Run: maior distância = melhor (OrderByDescending)
        // ✅ Desafios: menor tempo = melhor (OrderBy)
        var ordered = isDistanceBased
            ? ranking.scores.OrderByDescending(s => s.time).ThenBy(s => s.playerName).ToList()
            : ranking.scores.OrderBy(s => s.time).ThenBy(s => s.playerName).ToList();

        var list = new List<RankItemUI>(ordered.Count);
        for (int i = 0; i < ordered.Count; i++)
        {
            var s = ordered[i];
            list.Add(new RankItemUI
            {
                rank = i + 1,
                userId = s.userId,
                playerName = s.playerName,
                timeSec = s.time,
                isLocalPlayer = (s.userId == localUserId),
                isDistanceBased = isDistanceBased,  // Passa flag de tipo de métrica
                avatar = (avatars != null && avatars.TryGetValue(s.userId, out var av)) ? av : null
            });
        }
        return list;
    }
}
