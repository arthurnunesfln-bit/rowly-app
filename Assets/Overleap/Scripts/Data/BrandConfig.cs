using UnityEngine;

/// <summary>
/// Configuração de marca/branding para o jogo.
/// Cada academia/evento tem seu próprio BrandConfig.asset
/// </summary>
[CreateAssetMenu(fileName = "BrandConfig", menuName = "Rowly/Brand Config", order = 100)]
public class BrandConfig : ScriptableObject
{
    [Header("Identificação")]
    [Tooltip("Nome da marca (ex: Salvaa, Criarte, etc.)")]
    public string brandName = "Default";
    
    [Header("Avatar Selection Scene")]
    [Tooltip("Sprite do personagem masculino na UI (ui_avatar_player1_3d)")]
    public Sprite avatarSelectionMaleSprite;
    
    [Tooltip("Sprite do personagem feminino na UI (ui_avatar_player1_3d)")]
    public Sprite avatarSelectionFemaleSprite;
    
    [Header("Challenge Selection Scene")]
    [Tooltip("Sprite do personagem masculino na UI (ui_avatar_player1_3d)")]
    public Sprite challengeSelectionMaleSprite;
    
    [Tooltip("Sprite do personagem feminino na UI (ui_avatar_player1_3d)")]
    public Sprite challengeSelectionFemaleSprite;
    
    [Header("Game Scene - Player Materials")]
    [Tooltip("Material da camisa do personagem masculino")]
    public Material maleShirtMaterial;
    
    [Tooltip("Material da camisa do personagem feminino")]
    public Material femaleShirtMaterial;
    
    [Header("Game Scene - Environment")]
    [Tooltip("Material do barco do jogador")]
    public Material boatMaterial;
    
    [Tooltip("Material/Textura das boias Pyramid")]
    public Material pyramidBoatMaterial;
    
    [Tooltip("Material do modelo de checkpoint")]
    public Material checkpointMaterial;
}

