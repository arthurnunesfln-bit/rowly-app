using UnityEngine;

public class ButtonLoadScene : MonoBehaviour
{
    [SerializeField] private string _sceneName = "MainMenuScene";

    public void Execute()
    {
        SceneTransitionManager.LoadScene(_sceneName);
    }
}
