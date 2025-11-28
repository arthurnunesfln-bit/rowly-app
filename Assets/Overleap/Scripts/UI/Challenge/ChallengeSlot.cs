using UnityEngine;
using UnityEngine.UI;

public class ChallengeSlot : SelectionSlot<ChallengeId>
{
    public GameObject inactiveGraphic; // Grafico ativo
    public GameObject activeGraphic; // Grafico inativo

    public override void SetSelected(bool selected)
    {
        base.SetSelected(selected); // ativa/desativa highlight, se houver

        if (inactiveGraphic != null)
            inactiveGraphic.SetActive(!selected);

        if (activeGraphic != null)
            activeGraphic.SetActive(selected);
    }
}
