using UnityEngine;

public class RankingSeedBootstrap : MonoBehaviour
{
    [Header("Assets")]
    [SerializeField] RankingSeed seed;          // arraste seu ScriptableObject
    [SerializeField] AvatarCatalog avatarCatalog; // opcional (para avatares dos seeds)

    [Header("Opções")]
    [SerializeField] bool forceReseedOnBoot = false; // true para re-aplicar seed nesta execução

    void Awake()
    {
        if (seed == null)
        {
            Debug.LogWarning("[RankingSeedBootstrap] Nenhum RankingSeed atribuído.");
            return;
        }

        RankingSeeder.SeedIfNeeded(seed, avatarCatalog, forceReseedOnBoot);
        // este componente não precisa ficar vivo
        Destroy(this);
    }
}
