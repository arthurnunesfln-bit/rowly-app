# Solução de Metadata com PlayFab

## Status Atual: ✅ IMPLEMENTADO

O sistema agora **envia metadata ao PlayFab** junto com as estatísticas da corrida usando a Progression API.

## Implementação

### Campo Metadata Disponível no SDK

O PlayFab SDK possui suporte nativo para metadata em estatísticas através da classe `StatisticUpdate`:

```csharp
public class StatisticUpdate : PlayFabBaseModel
{
    public string Metadata;  // ✅ Suportado!
    public string Name;
    public List<string> Scores;
    public uint? Version;
}
```

**Limite:** 50 caracteres UTF-8

### Como Funciona

#### 1. Criação do Metadata (RaceController.cs)

Quando a corrida termina, o metadata é criado com as informações da corrida:

```csharp
var metadata = new RankingMetadata(
    GameManager.Instance.PlayerData.avatarKey,  // Avatar (ex: "male_01")
    0,                                          // Calorias (futuro)
    currentTime                                 // Tempo real gasto
);
```

#### 2. Submissão ao PlayFab (PlayFabRankingManager.cs)

O metadata é enviado junto com o score:

```csharp
// Validar tamanho (máximo 50 caracteres)
string metadataJson = metadata?.ToJson();
if (!string.IsNullOrEmpty(metadataJson) && metadataJson.Length > 50)
{
    Debug.LogWarning($"Metadata muito grande ({metadataJson.Length} chars), truncando...");
    metadataJson = metadataJson.Substring(0, 50);
}

// Enviar ao PlayFab
var statistics = new List<ProgressionModels.StatisticUpdate>
{
    new ProgressionModels.StatisticUpdate
    {
        Name = statName,
        Scores = new List<string> { scoreValue.ToString() },
        Metadata = metadataJson  // ✅ Enviado ao PlayFab!
    }
};
```

#### 3. Recuperação do Metadata

Quando o leaderboard é carregado do PlayFab:

```csharp
// Progression API retorna metadata automaticamente
foreach (var entry in leaderboardEntries)
{
    string metadata = entry.Metadata ?? "";
    var meta = RankingMetadata.FromJson(metadata);
    
    // Usar avatar, calorias, tempo...
    var avatarSprite = avatarCatalog.GetByKey(meta.avatar);
}
```

#### 4. Warning Automático (RankingMetadata.cs)

A classe valida automaticamente o tamanho do JSON:

```csharp
public string ToJson()
{
    string json = UnityEngine.JsonUtility.ToJson(this);
    
    if (json.Length > 50)
    {
        Debug.LogWarning($"[RankingMetadata] JSON excede 50 chars: {json.Length}");
    }
    
    return json;
}
```

## Estrutura do Metadata

```csharp
public class RankingMetadata
{
    public string avatar;      // Avatar key (ex: "male_01")
    public int calories;       // Calorias queimadas
    public float timeSpent;    // Tempo gasto (segundos)
}
```

**Exemplo de JSON:**
```json
{"avatar":"male_01","calories":0,"timeSpent":45.3}
```

**Tamanho:** ~47 caracteres ✅ (dentro do limite de 50)

## Vantagens da Solução

✅ **Metadata sincronizado entre dispositivos** - Armazenado no PlayFab  
✅ **Avatares de todos os jogadores visíveis** - Não apenas do jogador atual  
✅ **Zero API calls adicionais** - Metadata enviado junto com score  
✅ **Suporte nativo do SDK** - Sem workarounds ou gambiarras  
✅ **Validação automática** - Warning se exceder 50 caracteres  
✅ **Cache local preservado** - Sistema de cache continua funcionando  

## Limitações e Validações

⚠️ **Limite de 50 caracteres UTF-8** (PlayFab)
- Sistema valida e trunca automaticamente se necessário
- JSON atual: ~47 caracteres (dentro do limite)

⚠️ **Metadata opcional**
- Se metadata falhar, score ainda é submetido com sucesso
- Fallback para jogador atual funciona (compatibilidade)

## Cenários de Uso

### 1. Free Run (Modo Livre)
- **Score:** Distância percorrida (metros)
- **Metadata:** Avatar + tempo gasto (para ghost linear)

### 2. Desafios Fixos (100m, 250m, 500m)
- **Score:** Tempo decorrido (milissegundos)
- **Metadata:** Avatar + calorias (futuro)

### 3. Rankings Semanais/Lifetime
- **Score:** Distância acumulada (metros)
- **Metadata:** Avatar do jogador

## Casos Especiais

### Jogador Sem Metadata (Score Antigo)

Se um score foi submetido antes da implementação de metadata:

```csharp
string metadata = entry.Metadata ?? "";
if (string.IsNullOrEmpty(metadata))
{
    // Fallback para jogador atual (compatibilidade)
    if (entry.PlayFabId == currentPlayerId)
    {
        var meta = new RankingMetadata(playerAvatar);
        metadata = meta.ToJson();
    }
}
```

### Metadata Muito Grande

Sistema valida e trunca automaticamente:

```csharp
// PlayFabRankingManager.cs valida antes de enviar
if (metadataJson.Length > 50)
{
    Debug.LogWarning("Metadata muito grande, truncando...");
    metadataJson = metadataJson.Substring(0, 50);
}

// RankingMetadata.ToJson() também emite warning
if (json.Length > 50)
{
    Debug.LogWarning($"[RankingMetadata] JSON excede 50 chars");
}
```

## Migração de Dados Antigos

Scores submetidos **antes** desta implementação:
- ✅ Continuam funcionando normalmente
- ⚠️ Não possuem metadata
- ✅ Fallback local funciona para jogador atual
- ℹ️ Outros jogadores aparecem sem avatar (placeholder)

**Solução:** Jogadores precisam submeter novo score para ter metadata no PlayFab.

## Testando o Sistema

### 1. Submeter Score com Metadata
```csharp
var metadata = new RankingMetadata("male_01", 100, 45.5f);
PlayFabRankingManager.Instance.SubmitScore(distance, challengeId, metadata);
```

### 2. Verificar no Console do PlayFab
- Acessar Title Data > Leaderboards
- Selecionar statística (ex: "brazil_free_distance")
- Ver metadata na coluna "Metadata"

### 3. Buscar Leaderboard
```csharp
PlayFabRankingManager.Instance.LoadLeaderboard(challengeId, (entries) => {
    foreach (var entry in entries)
    {
        var meta = entry.GetMetadata();
        Debug.Log($"Avatar: {meta.avatar}, Tempo: {meta.timeSpent}");
    }
});
```

## Troubleshooting

### Metadata não aparece no ranking

**Causa:** Score foi submetido antes da implementação  
**Solução:** Submeter novo score com metadata

### Avatar não carrega na UI

**Causa:** Metadata vazio ou avatar key inválida  
**Solução:** 
- Verificar `entry.Metadata` no log
- Verificar se avatar key existe no `AvatarCatalog`
- Usar fallback/placeholder para avatares ausentes

### Warning "Metadata muito grande"

**Causa:** JSON ultrapassou 50 caracteres  
**Solução:** Reduzir dados ou usar chaves abreviadas:
```csharp
// Versão abreviada (se necessário)
{"a":"male_01","c":100,"t":45.5}  // 33 chars
```

## Referências

- **PlayFab SDK:** `Assets/PlayFabSDK/Progression/PlayFabProgressionModels.cs` (linha 917)
- **Submissão:** `Assets/Overleap/Scripts/Core/PlayFabRankingManager.cs` (linha 200)
- **Criação:** `Assets/Overleap/Scripts/Gameplay/RaceController.cs` (linha 353)
- **Estrutura:** `Assets/Overleap/Scripts/Data/RankingMetadata.cs`

---

**Última atualização:** Outubro 2025  
**Status:** ✅ Produção
