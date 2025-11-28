using System.Collections;
using UnityEngine;

public class ActivateChildrenOnWaterTrigger : MonoBehaviour
{
    [Header("Tempo que os objetos ficarão ativos (em segundos)")]
    public float activeDuration = 2f;

    [Header("Objeto pai com os filhos que serão ativados")]
    public GameObject parentObject;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("water"))
        {
            Debug.Log("Entrou em trigger com água, ativando filhos.");
            StartCoroutine(ActivateAndDeactivate());
        }
    }

    private IEnumerator ActivateAndDeactivate()
    {
        if (parentObject == null)
        {
            Debug.LogWarning("Nenhum objeto pai foi atribuído.");
            yield break;
        }

        // Ativar filhos
        foreach (Transform child in parentObject.transform)
        {
            child.gameObject.SetActive(true);
        }

        // Esperar pelo tempo definido
        yield return new WaitForSeconds(activeDuration);

        // Desativar filhos
        foreach (Transform child in parentObject.transform)
        {
            child.gameObject.SetActive(false);
        }
    }
}
