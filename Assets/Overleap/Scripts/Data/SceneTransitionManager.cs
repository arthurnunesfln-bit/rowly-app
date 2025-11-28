using UnityEngine.SceneManagement;
using UnityEngine;

public static class SceneTransitionManager
{
    public static string sceneToLoad = "";

    // histórico de cenas reais (ignora a LoadingScene)
    public static string PreviousNonLoadingScene { get; private set; } = null;
    public static string CurrentNonLoadingScene { get; private set; } = null;

    private const string LoadingSceneName = "LoadingScene";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == LoadingSceneName) return;

        // shift: current vira previous, e atualiza current
        PreviousNonLoadingScene = CurrentNonLoadingScene;
        CurrentNonLoadingScene = scene.name;

        // Força a liberação de memória após nova cena
        Resources.UnloadUnusedAssets();
        System.GC.Collect();
    }

    // ===== API pública =====
    public static void LoadScene(string sceneName, bool useLoading = false)
    {
        if (AudioController.Instance != null)
            AudioController.Instance.StopAllSFX();

        if (useLoading && sceneName != LoadingSceneName)
        {
            sceneToLoad = sceneName;
            SceneManager.LoadScene(LoadingSceneName);
        }
        else
        {
            // carrega direto, sem cena de loading
            SceneManager.LoadScene(sceneName);
        }
    }

    public static void LoadNextScene(bool useLoading = false)
    {
        int currentIndex = SceneManager.GetActiveScene().buildIndex;
        LoadSceneByIndex(currentIndex + 1, useLoading);
    }

    public static void LoadPreviousScene(bool useLoading = false)
    {
        int currentIndex = SceneManager.GetActiveScene().buildIndex;
        LoadSceneByIndex(currentIndex - 1, useLoading);
    }

    // ===== Interno =====
    private static void LoadSceneByIndex(int index, bool useLoading = false)
    {
        if (useLoading)
        {
            // resolve nome do índice alvo para guardar em sceneToLoad
            string targetName = SceneUtility.GetScenePathByBuildIndex(index);
            if (!string.IsNullOrEmpty(targetName))
            {
                // SceneUtility retorna o path; precisamos do nome
                int slash = targetName.LastIndexOf('/');
                int dot = targetName.LastIndexOf('.');
                string nameOnly = (slash >= 0 && dot > slash)
                    ? targetName.Substring(slash + 1, dot - (slash + 1))
                    : SceneManager.GetSceneByBuildIndex(index).name;

                sceneToLoad = nameOnly;
                SceneManager.LoadScene(LoadingSceneName);
            }
            else
            {
                // fallback: carrega direto
                SceneManager.LoadScene(index);
            }
        }
        else
        {
            SceneManager.LoadScene(index);
        }
    }
}