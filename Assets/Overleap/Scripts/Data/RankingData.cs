using System;
using System.Collections.Generic;

[Serializable]
public class PlayerScore
{
    public string userId;
    public string playerName;
    public float time;
    public int distanceMeters;  // NOVO: para Free Run
}

[Serializable]
public class Ranking
{
    public List<PlayerScore> scores = new List<PlayerScore>();
}