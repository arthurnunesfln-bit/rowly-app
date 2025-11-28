using UnityEngine;

public class SpawnEffectOnWaterTrigger : MonoBehaviour
{
    public GameObject effectPrefab;
    public Vector3 spawnOffset = Vector3.up * 0.1f;

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log("Entrou no trigger com: " + other.gameObject.name);

        if (other.CompareTag("water"))
        {
            Debug.Log("Contato com WATER via trigger detectado.");

            if (effectPrefab != null)
            {
                Vector3 spawnPosition = transform.position + spawnOffset;
                Instantiate(effectPrefab, spawnPosition, Quaternion.identity);
                Debug.Log("Efeito instanciado em: " + spawnPosition);
            }
            else
            {
                Debug.LogWarning("Prefab de efeito não atribuído.");
            }
        }
    }
}
