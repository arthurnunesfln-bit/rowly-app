using System;
using System.Linq;
using UnityEngine;

public class RankingScreenToggles : MonoBehaviour
{
    [Header("Objetos a (des)ativar")]
    [SerializeField] GameObject backButton;
    [SerializeField] GameObject advanceButton;
    [SerializeField] GameObject arrowsGroup;

    [Header("Cenas de origem")]
    [SerializeField] string[] selectionScenes = { 
        "4.1.ChallengeSelectionScene", 
        "4.Home", 
        "4.2.FreeRow" 
    };
    [SerializeField] string[] gameplayResultScenes = { "ResultScene" };

    void Start()
    {
        string origin = SceneTransitionManager.PreviousNonLoadingScene ?? "";

        bool fromSelection = selectionScenes != null &&
            selectionScenes.Any(s => EndsWithScene(origin, s));

        bool fromGameplay = gameplayResultScenes != null &&
            gameplayResultScenes.Any(s => EndsWithScene(origin, s));

        if (backButton) backButton.SetActive(fromSelection);
        if (arrowsGroup) arrowsGroup.SetActive(fromSelection);
        if (advanceButton) advanceButton.SetActive(fromGameplay);
    }

    static bool EndsWithScene(string origin, string sceneName)
    {
        if (string.IsNullOrEmpty(origin) || string.IsNullOrEmpty(sceneName)) return false;
        return origin.Equals(sceneName, StringComparison.OrdinalIgnoreCase)
            || origin.EndsWith(sceneName, StringComparison.OrdinalIgnoreCase);
    }
}
