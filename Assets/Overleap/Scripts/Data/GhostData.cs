using System;
using System.Collections.Generic;

[Serializable]
public class GhostDataPoint
{
    public float timestamp;
    public float distance;
}

[Serializable]
public class GhostReplay
{
    // A list of data points that represent the entire race
    public List<GhostDataPoint> dataPoints = new List<GhostDataPoint>();
}