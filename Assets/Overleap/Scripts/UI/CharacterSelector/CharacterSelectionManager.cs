using UnityEngine;

public class CharacterSelectionManager : SelectionManager<CharacterId>
{
    private CharacterId temporarySelectedCharacter;

    protected override void OnSlotSelected(CharacterId id)
    {
        // Apenas atualizar seleção local, sem salvar
        temporarySelectedCharacter = id;
    }

    public void SaveCharacterChoice()
    {
        var gm = GameManager.Instance;
        
        // Atualizar characterId e avatar (sem salvar ainda)
        gm.SetCharacter(temporarySelectedCharacter);
        gm.EnsureAvatarForCurrentCharacter();
        
        // Salvar UMA VEZ depois de ambas as atualizações
        gm.SavePlayerData();
    }
    
    /// <summary>
    /// Navega para a próxima cena baseado na origem do acesso (login ou perfil).
    /// Deve ser chamado após SaveCharacterChoice().
    /// </summary>
    public void NavigateAfterSave()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogError("[CharacterSelectionManager] GameManager não encontrado!");
            return;
        }
        
        bool fromProfile = GameManager.Instance.avatarFromProfile;
        
        if (fromProfile)
        {
            // Acesso do perfil: voltar para o perfil
            SceneTransitionManager.LoadScene("7.ProfileScene");
            Debug.Log("[CharacterSelectionManager] Navegando para ProfileScene (acesso do perfil)");
        }
        else
        {
            // Acesso do login: ir para Home
            SceneTransitionManager.LoadScene("4.Home");
            Debug.Log("[CharacterSelectionManager] Navegando para Home (acesso do login)");
        }
    }

    public override void SelectSlot(SelectionSlot<CharacterId> slot)
    {
        base.SelectSlot(slot);
        slot.transform.SetAsLastSibling();
    }
}
