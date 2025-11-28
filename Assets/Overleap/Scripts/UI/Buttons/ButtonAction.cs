using UnityEngine;
using UnityEngine.SceneManagement;

public class ButtonAction : MonoBehaviour
{
    public enum ActionType { Next, Back, LoadByName, Tutorial, StartChallenge }
    public ActionType action;
    public string sceneName; // usado se ActionType = LoadByName
    public string tutorialSceneName; // usado se ActionType = LoadByName
    public bool useLoading = false; // usado se ActionType = LoadByName

    public void OnClick()
    {
        switch (action)
        {
            case ActionType.Next:
                SceneTransitionManager.LoadNextScene(useLoading);
                break;
            case ActionType.Back:
                SceneTransitionManager.LoadPreviousScene(useLoading);
                break;
            case ActionType.LoadByName:
                SceneTransitionManager.LoadScene(sceneName, useLoading);
                break;
            case ActionType.Tutorial:
                // Acesso manual ao tutorial
                GameManager.Instance.tutorialFromManualAccess = true;
                SceneTransitionManager.LoadScene(tutorialSceneName, useLoading);
                break;
            case ActionType.StartChallenge:
                // Verificar se deve mostrar tutorial antes de iniciar desafio
                if (GameManager.Instance.isNewPlayer)
                {
                    // Player novo: mostrar tutorial primeiro (AUTOMÁTICO)
                    GameManager.Instance.tutorialFromManualAccess = false;
                    SceneTransitionManager.LoadScene(tutorialSceneName, useLoading);
                    // Marcar como visto quando for para o tutorial automaticamente
                    GameManager.Instance.MarkTutorialAsSeen();
                }
                else
                {
                    // Player que já viu tutorial: ir direto para o desafio
                    SceneTransitionManager.LoadScene(sceneName, useLoading);
                }
                break;
        }
    }
}
