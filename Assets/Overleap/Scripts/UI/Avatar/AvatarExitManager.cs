using UnityEngine;

/// <summary>
/// Gerencia quais botões de navegação devem aparecer na seleção de avatar
/// baseado em como o jogador chegou lá (login ou perfil).
/// </summary>
public class AvatarExitManager : MonoBehaviour
{
    [Header("Botões de Navegação - Acesso do Login")]
    [SerializeField] private GameObject buttonBackToLogin;      // Voltar para LoginScene (acesso do login)
    [SerializeField] private GameObject buttonAdvanceToHome;   // Avançar para Home (acesso do login)
    
    [Header("Botões de Navegação - Acesso do Perfil")]
    [SerializeField] private GameObject buttonAdvanceToProfile; // Voltar para ProfileScene (acesso do perfil)
    
    void Start()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogError("[AvatarExitManager] GameManager não encontrado!");
            return;
        }

        // Ativar os botões corretos baseado na flag
        bool fromProfile = GameManager.Instance.avatarFromProfile;

        // Acesso do Login (nova conta)
        if (buttonBackToLogin != null)
        {
            buttonBackToLogin.SetActive(!fromProfile);
        }
        
        if (buttonAdvanceToHome != null)
        {
            buttonAdvanceToHome.SetActive(!fromProfile);
        }

        // Acesso do Perfil (editar avatar)
        if (buttonAdvanceToProfile != null)
        {
            buttonAdvanceToProfile.SetActive(fromProfile);
        }

        Debug.Log($"[AvatarExitManager] Acesso do perfil: {fromProfile} | Botões ativos: {(fromProfile ? "Voltar para Perfil" : "Voltar para Login / Avançar para Home")}");
    }
}


