using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class RankingSeeder
{
    // aumente quando trocar os dados do seed para for�ar re-seed
    const string SeedVersionKey = "ranking_seed_version";
    const int CurrentSeedVersion = 1;

    /// <summary>
    /// Popula ranking_100/250/500 e, se tiver AvatarCatalog, grava playerdata_* para cada seed.
    /// S� roda se a vers�o atual do seed ainda n�o foi aplicada, a menos que force=true.
    /// </summary>
    public static void SeedIfNeeded(RankingSeed seed, AvatarCatalog catalog = null, bool force = false)
    {
        if (seed == null) return;

        int last = PlayerPrefs.GetInt(SeedVersionKey, 0);
        if (!force && last >= CurrentSeedVersion) return;

        SeedDistance(100, seed.distance100, catalog);
        SeedDistance(250, seed.distance250, catalog);
        SeedDistance(500, seed.distance500, catalog);

        PlayerPrefs.SetInt(SeedVersionKey, CurrentSeedVersion);
        PlayerPrefs.Save();
        Debug.Log($"[RankingSeeder] Seed aplicado (v{CurrentSeedVersion}).");
    }

    static void SeedDistance(int meters, List<RankingSeed.SeedEntry> entries, AvatarCatalog catalog)
    {
        if (entries == null || entries.Count == 0) return;

        // carrega ranking existente (se houver)
        string key = $"ranking_{meters}";
        Ranking ranking = LoadRanking(key) ?? new Ranking { scores = new List<PlayerScore>() };

        // �ndice por userId para atualizar/evitar duplicados
        var index = new Dictionary<string, PlayerScore>();
        foreach (var s in ranking.scores)
            if (!string.IsNullOrEmpty(s.userId) && !index.ContainsKey(s.userId))
                index[s.userId] = s;

        int createdPD = 0;
        foreach (var e in entries)
        {
            if (string.IsNullOrEmpty(e.userId)) continue;

            // atualiza ou insere score
            if (index.TryGetValue(e.userId, out var existing))
            {
                // mant�m o melhor tempo (menor)
                if (e.time < existing.time) existing.time = e.time;
                existing.playerName = e.playerName;
            }
            else
            {
                var ps = new PlayerScore { userId = e.userId, playerName = e.playerName, time = e.time };
                ranking.scores.Add(ps);
                index[e.userId] = ps;
            }

            // grava PlayerData do seed (para resolver avatar no ranking)
            if (catalog != null)
            {
                var pd = new PlayerData
                {
                    phoneE164 = e.userId,                  // usamos userId do seed como chave
                    displayName = e.playerName,
                    internalCode = "SEED",
                    characterId = (int)e.characterId,
                    avatarKey = catalog.GetRandomKey(e.characterId)
                };
                PlayerPrefs.SetString("playerdata_" + e.userId, JsonUtility.ToJson(pd));
                createdPD++;
            }
        }

        // ordena crescente por tempo e limita a 10
        ranking.scores = ranking.scores.OrderBy(s => s.time).Take(10).ToList();

        // salva
        PlayerPrefs.SetString(key, JsonUtility.ToJson(ranking));
        PlayerPrefs.Save();
        Debug.Log($"[RankingSeeder] {meters}m: {ranking.scores.Count} entradas. PlayerData criados/atualizados: {createdPD}.");
    }

    static Ranking LoadRanking(string key)
    {
        var json = PlayerPrefs.GetString(key, "");
        if (string.IsNullOrEmpty(json)) return null;
        try { return JsonUtility.FromJson<Ranking>(json); }
        catch { return null; }
    }
}
