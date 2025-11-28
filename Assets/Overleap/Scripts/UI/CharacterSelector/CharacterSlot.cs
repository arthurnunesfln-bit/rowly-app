using UnityEngine;
using UnityEngine.UI;

public class CharacterSlot : SelectionSlot<CharacterId>
{
    public GameObject shapeGraphic;       // Shape laranja
    public GameObject modelGraphic; // Modelo do personagem

    public override void SetSelected(bool selected)
    {
        base.SetSelected(selected); // ativa/desativa highlight, se houver

        if (shapeGraphic != null)
            shapeGraphic.SetActive(!selected);

        if (modelGraphic != null)
            modelGraphic.SetActive(selected);
    }
}