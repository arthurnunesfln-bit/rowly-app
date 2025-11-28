using UnityEngine;

/// <summary>
/// Gerencia qual botão "X" deve aparecer no tutorial
/// baseado em como o jogador chegou lá (manual ou automático)
/// </summary>
public class TutorialExitManager : MonoBehaviour
{
    [Header("Botões de Saída")]
    [SerializeField] private GameObject buttonExitToGame;       // X que vai para 5.GameScene (acesso automático)
    [SerializeField] private GameObject buttonExitToChallenge;  // X que volta para 4.Home (acesso manual)

    void Start()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogError("[TutorialExitManager] GameManager não encontrado!");
            return;
        }

        // Ativar o botão correto baseado na flag
        bool isManualAccess = GameManager.Instance.tutorialFromManualAccess;

        if (buttonExitToGame != null)
        {
            buttonExitToGame.SetActive(!isManualAccess); // Ativa se acesso automático
        }

        if (buttonExitToChallenge != null)
        {
            buttonExitToChallenge.SetActive(isManualAccess); // Ativa se acesso manual
        }

        Debug.Log($"[TutorialExitManager] Acesso manual: {isManualAccess} | Botão ativo: {(isManualAccess ? "Voltar para Home" : "Ir para jogo")}");
    }
}

