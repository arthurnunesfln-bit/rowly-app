using UnityEngine;

/// <summary>
/// Botão que inicia o treino livre diretamente.
/// Seta o challenge como Livre e carrega a GameScene.
/// </summary>
public class ButtonStartFreeRow : MonoBehaviour
{
    public void OnClick()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogError("[ButtonStartFreeRow] GameManager.Instance é null!");
            return;
        }
        
        // Setar o modo livre
        GameManager.Instance.SetChallenge(ChallengeId.Livre);
        
        // Carregar a cena do jogo com loading
        SceneTransitionManager.LoadScene("5.GameScene", useLoading: true);
        
        Debug.Log("[ButtonStartFreeRow] Modo livre iniciado - carregando GameScene com loading");
    }
}

