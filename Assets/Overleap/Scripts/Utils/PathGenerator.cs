using UnityEngine;

public class PathGenerator : MonoBehaviour
{
    public GameObject markerPrefab;
    public int totalMarkers = 100;
    public float spacing = 1.0f;
    public Color color1 = Color.green;
    public Color color2 = Color.yellow;

    void Start()
    {
        for (int i = 0; i < totalMarkers; i++)
        {
            Vector3 position = new Vector3(transform.position.x, transform.position.y, transform.position.z - i * spacing);

            GameObject marker = Instantiate(markerPrefab, position, Quaternion.identity, transform);
            marker.name = $"Marker_{i + 1}m";

            if (i % 2 == 0)
            {
                marker.GetComponent<Renderer>().material.color = color1;
            }
            else
            {
                marker.GetComponent<Renderer>().material.color = color2;
            }
        }
    }
}