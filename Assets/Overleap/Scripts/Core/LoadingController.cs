using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LoadingController : MonoBehaviour
{
    void Start()
    {
        StartCoroutine(LoadSceneAsync());
    }

    IEnumerator LoadSceneAsync()
    {
        if (string.IsNullOrWhiteSpace(SceneTransitionManager.sceneToLoad))
        {
            Debug.LogWarning("Cena a ser carregada não definida...");
            yield break;
        }

        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(SceneTransitionManager.sceneToLoad);
        asyncLoad.allowSceneActivation = false;

        while (!asyncLoad.isDone)
        {
            if (asyncLoad.progress >= 0.9f)
            {
                asyncLoad.allowSceneActivation = true;
            }
            yield return null;
        }
    }
}