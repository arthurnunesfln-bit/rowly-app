using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "RankingSeed", menuName = "REMO/Ranking Seed", order = 0)]
public class RankingSeed : ScriptableObject
{
    [Serializable]
    public class SeedEntry
    {
        public string userId;        // use prefixo "seed:..."
        public string playerName;
        public float time;          // segundos (menor = melhor)
        public CharacterId characterId;
    }

    // 100m — tempos fracos (36s a 45s)
    public List<SeedEntry> distance100 = new List<SeedEntry>
    {
        new SeedEntry{ userId="seed:ana",     playerName="Ana",     time=36.2f, characterId=CharacterId.Female },
        new SeedEntry{ userId="seed:bruno",   playerName="Bruno",   time=37.4f, characterId=CharacterId.Male   },
        new SeedEntry{ userId="seed:carla",   playerName="Carla",   time=38.6f, characterId=CharacterId.Female },
        new SeedEntry{ userId="seed:diego",   playerName="Diego",   time=39.8f, characterId=CharacterId.Male   },
        new SeedEntry{ userId="seed:elisa",   playerName="Elisa",   time=40.7f, characterId=CharacterId.Female },
        new SeedEntry{ userId="seed:felipe",  playerName="Felipe",  time=41.3f, characterId=CharacterId.Male   },
        new SeedEntry{ userId="seed:gi",      playerName="Gi",      time=42.1f, characterId=CharacterId.Female },
        new SeedEntry{ userId="seed:hugo",    playerName="Hugo",    time=43.0f, characterId=CharacterId.Male   },
        new SeedEntry{ userId="seed:isabela", playerName="Isabela", time=44.2f, characterId=CharacterId.Female },
        new SeedEntry{ userId="seed:joao",    playerName="João",    time=45.0f, characterId=CharacterId.Male   },
    };

    // 250m — tempos fracos (110s a 135s)
    public List<SeedEntry> distance250 = new List<SeedEntry>
    {
        new SeedEntry{ userId="seed:karen",   playerName="Karen",   time=110.8f, characterId=CharacterId.Female },
        new SeedEntry{ userId="seed:leo",     playerName="Leo",     time=113.6f, characterId=CharacterId.Male   },
        new SeedEntry{ userId="seed:mari",    playerName="Mari",    time=116.4f, characterId=CharacterId.Female },
        new SeedEntry{ userId="seed:nuno",    playerName="Nuno",    time=119.1f, characterId=CharacterId.Male   },
        new SeedEntry{ userId="seed:olivia",  playerName="Olívia",  time=121.9f, characterId=CharacterId.Female },
        new SeedEntry{ userId="seed:paulo",   playerName="Paulo",   time=124.7f, characterId=CharacterId.Male   },
        new SeedEntry{ userId="seed:queila",  playerName="Queila",  time=127.2f, characterId=CharacterId.Female },
        new SeedEntry{ userId="seed:rafa",    playerName="Rafa",    time=129.5f, characterId=CharacterId.Male   },
        new SeedEntry{ userId="seed:sara",    playerName="Sara",    time=132.1f, characterId=CharacterId.Female },
        new SeedEntry{ userId="seed:tiago",   playerName="Tiago",   time=135.0f, characterId=CharacterId.Male   },
    };

    // 500m — tempos fracos (250s a 270s)
    public List<SeedEntry> distance500 = new List<SeedEntry>
    {
        new SeedEntry{ userId="seed:uly",     playerName="Uly",     time=250.1f, characterId=CharacterId.Female },
        new SeedEntry{ userId="seed:victor",  playerName="Victor",  time=252.8f, characterId=CharacterId.Male   },
        new SeedEntry{ userId="seed:wendy",   playerName="Wendy",   time=255.6f, characterId=CharacterId.Female },
        new SeedEntry{ userId="seed:xavier",  playerName="Xavier",  time=258.2f, characterId=CharacterId.Male   },
        new SeedEntry{ userId="seed:yara",    playerName="Yara",    time=260.9f, characterId=CharacterId.Female },
        new SeedEntry{ userId="seed:zeca",    playerName="Zeca",    time=263.3f, characterId=CharacterId.Male   },
        new SeedEntry{ userId="seed:bel",     playerName="Bel",     time=265.7f, characterId=CharacterId.Female },
        new SeedEntry{ userId="seed:cauã",    playerName="Cauã",    time=267.5f, characterId=CharacterId.Male   },
        new SeedEntry{ userId="seed:debora",  playerName="Débora",  time=268.9f, characterId=CharacterId.Female },
        new SeedEntry{ userId="seed:edu",     playerName="Edu",     time=270.0f, characterId=CharacterId.Male   },
    };
}