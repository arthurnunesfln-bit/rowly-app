# Sistema de Ranking Otimizado

## Visão Geral

Sistema de ranking integrado com PlayFab que maximiza performance e economia de API calls através de cache inteligente e atualização local.

## Arquitetura

### Componentes Principais

1. **RankingPreloader** - Pré-carrega rankings na cena inicial
2. **PlayFabRankingManager** - Gerencia API do PlayFab e cache local
3. **RankingUIController** - Exibe rankings na UI
4. **RankingMetadata** - Dados adicionais (avatar, calorias, etc.)

## Fluxo de Dados

### 1. Inicialização (Cena 1 - ConnectionScene)

```
[RankingPreloader.Start()]
  ↓
[ShouldRefreshRankings()]
  → Verifica timestamp (>2h?) OU
  → Verifica nova sessão?
  ↓
[PreloadAllRankingsCoroutine()]
  → Busca 100m, 250m, 500m, Free (4 calls)
  → Busca Weekly, Lifetime se logado (2 calls)
  → Total: 4-6 API calls
  ↓
[Cache salvo em PlayerPrefs]
```

**Setup:**
1. Adicionar `RankingPreloader` component em um GameObject da cena `1.ConnectionScene`
2. Configurar `refreshIntervalHours = 2`
3. Marcar `preloadOnStart = true`

### 2. Após Treino/Desafio

```
[Player termina treino]
  ↓
[SubmitScore(time, distance, metadata)]
  → Envia para PlayFab (1 call)
  ↓
[OnScoreSubmitSuccess]
  ↓
[UpdateLocalCacheAfterSubmit()]
  → Atualiza cache local (0 calls)
  → Reordena rankings
  → Salva em PlayerPrefs
```

**Resultado:** Apenas 1 API call por treino, cache sempre atualizado.

### 3. Visualização de Ranking

```
[Abrir cena de ranking]
  ↓
[RankingUIController.ShowForChallenge()]
  → Mostra cache imediatamente (0 calls)
  → Status: "Atualizando..."
  ↓
[LoadFromPlayFab()] (em background)
  → Busca ranking atualizado (1 call)
  → Substitui UI quando chegar
```

**Navegação entre tabs:** Zero API calls (usa cache).

### 4. Display de Recordista (Cards de Desafio)

```
[ChallengeRecordDisplay.UpdateDisplay()]
  ↓
[GetTop1FromCache(challengeDistance)]
  → Lê do cache (0 calls)
  → Retorna LeaderboardEntry ou null
  ↓
[Exibe nome, tempo, avatar]
```

## API Principal

### PlayFabRankingManager

#### Submeter Score (com metadata)
```csharp
var metadata = new RankingMetadata(
    avatar: "male_01",
    calories: 150,
    timeSpent: 245f
);

PlayFabRankingManager.Instance.SubmitScore(
    time: 85.5f,
    challengeDistance: 100,
    raceRecording: ghostReplay,
    metadata: metadata
);
```

#### Buscar Top 1 (instantâneo)
```csharp
var top1 = PlayFabRankingManager.Instance.GetTop1FromCache(100);
if (top1 != null)
{
    Debug.Log($"Recordista: {top1.DisplayName} - {top1.TimeInSeconds:F2}s");
    
    // Extrair metadata
    var meta = top1.GetMetadata();
    Debug.Log($"Avatar: {meta.avatar}, Calorias: {meta.calories}");
}
```

#### Buscar Ranking Completo
```csharp
// Use RankingUIController - já implementa cache-first
// OU chame manualmente:

PlayFabRankingManager.Instance.GetAcademyLeaderboard(
    challengeDistance: 100,
    maxResults: 50,
    onSuccess: (entries) => {
        foreach (var entry in entries)
        {
            Debug.Log($"{entry.Position}. {entry.DisplayName} - {entry.TimeInSeconds:F2}s");
        }
    },
    onFailure: (error) => {
        Debug.LogError($"Erro: {error}");
    }
);
```

#### Atualizar Cache Após Score (automático)
```csharp
// Chamado automaticamente em OnScoreSubmitSuccess
// Mas pode ser chamado manualmente se necessário:

PlayFabRankingManager.Instance.UpdateLocalCacheAfterSubmit(
    time: 85.5f,
    challengeDistance: 100,
    metadata: metadata
);
```

## Metadata do Ranking

### ✅ Metadata Enviado ao PlayFab
O sistema agora **envia metadata ao PlayFab** junto com as estatísticas da corrida. Isso permite que todos os jogadores vejam avatares e informações adicionais no ranking.

**Características:**
- ✅ Metadata sincronizado com PlayFab (todos dispositivos)
- ✅ Avatares de todos os jogadores visíveis
- ✅ Zero API calls adicionais (enviado com score)
- ⚠️ Limite de 50 caracteres UTF-8 (validado automaticamente)
- ✅ Fallback local para scores antigos (compatibilidade)

### Estrutura
```csharp
public class RankingMetadata
{
    public string avatar;      // Avatar key (ex: "male_01")
    public int calories;       // Calorias queimadas
    public float timeSpent;    // Tempo gasto (segundos)
}
```

**Exemplo de JSON:** `{"avatar":"male_01","calories":0,"timeSpent":45.3}` (~47 chars ✅)

### Como Funciona
1. **Ao submeter score:** Metadata criado com avatar + dados da corrida
2. **Validação:** Sistema verifica se JSON não ultrapassa 50 caracteres
3. **Envio ao PlayFab:** Metadata enviado junto com `StatisticUpdate`
4. **Ao carregar ranking:** Metadata retorna automaticamente do PlayFab
5. **Fallback:** Scores antigos sem metadata usam fallback local

### Extrair Metadata
```csharp
LeaderboardEntry entry = ...;
var metadata = entry.GetMetadata();

if (!string.IsNullOrEmpty(metadata.avatar))
{
    var sprite = GameManager.Instance.AvatarCatalog.GetByKey(metadata.avatar);
    avatarImage.sprite = sprite;
}

// Para outros jogadores, usar fallback
if (sprite == null)
{
    sprite = placeholderAvatar;
}
```

## Tipos de Ranking

| Tipo | challengeDistance | Ordenação | Unidade |
|------|------------------|-----------|---------|
| 100m | `100` | ASC (menor tempo) | segundos |
| 250m | `250` | ASC (menor tempo) | segundos |
| 500m | `500` | ASC (menor tempo) | segundos |
| Free Run | `-1` | DESC (maior distância) | metros |
| Weekly | `-2` | DESC (maior distância) | metros |
| Lifetime | `-3` | DESC (maior distância) | metros |

## Custos de API (PlayFab)

### Cenário: 20 alunos/dia, 40 treinos/dia

| Operação | Calls/dia | Frequência |
|----------|-----------|------------|
| Preload inicial | 4-6 | Uma vez (ou a cada 2h) |
| Submit score | 40 | Por treino |
| Abrir ranking | 0-10 | Cache-first |
| **Total** | **~50** | **15% do free tier** |

**Free tier do PlayFab:** 10.000 calls/mês = ~333 calls/dia

## Cache Local

### Localização
- **PlayerPrefs** (persistente entre sessões)
- Keys: `RankingCache_{academyId}_{challengeDistance}`
- Exemplo: `RankingCache_ACAD123_100`

### Expiração
- **2 horas** (configurável em `RankingPreloader.refreshIntervalHours`)
- **Nova sessão** detecta automaticamente

### Estrutura
```json
{
  "entries": [...],
  "academyId": "ACAD123",
  "challengeDistance": 100,
  "timestamp": 638123456789012345
}
```

## Modo Offline

- ✅ Rankings exibidos do cache (podem ter dias)
- ✅ Navegação entre tabs funciona normalmente
- ❌ Submit de scores falha (requer conexão)
- ⚠️ Display mostra badge "Offline – exibindo dados salvos"

## Troubleshooting

### "Cache não encontrado"
**Causa:** Primeira execução ou cache limpo
**Solução:** RankingPreloader baixa automaticamente

### "Ranking vazio após treino"
**Causa:** UpdateLocalCacheAfterSubmit não chamado
**Solução:** Verificar se OnScoreSubmitSuccess está sendo chamado

### "Avatares não aparecem"
**Causa:** Metadata não foi enviado ou AvatarCatalog não configurado
**Solução:** Verificar metadata no SubmitScore e GameManager.AvatarCatalog

### "Muitas API calls"
**Causa:** Cache expirando muito rápido
**Solução:** Aumentar `refreshIntervalHours` no RankingPreloader

## Exemplo Completo

```csharp
// 1. No fim do treino
var metadata = new RankingMetadata(
    GameManager.Instance.PlayerData.avatarKey,
    caloriesBurned,
    timeSpent
);

PlayFabRankingManager.Instance.SubmitScore(
    finalTime,
    challengeDistance,
    ghostReplay,
    metadata
);

// 2. No card de desafio
var top1 = PlayFabRankingManager.Instance.GetTop1FromCache(100);
recordNameText.text = top1?.DisplayName ?? "---";
recordTimeText.text = top1 != null ? $"{top1.TimeInSeconds:F2}s" : "---";

// 3. Na tela de ranking (automático)
// RankingUIController já implementa cache-first + online update

// 4. Forçar refresh (se necessário)
FindObjectOfType<RankingPreloader>()?.ForceRefreshRankings();
```

## Próximos Passos

- [ ] Adicionar RankingPreloader na cena 1.ConnectionScene
- [ ] Testar fluxo: login → treino → ranking
- [ ] Verificar metadata sendo enviado corretamente
- [ ] Implementar ChallengeRecordDisplay nos cards de desafio
- [ ] Configurar expiração de cache conforme necessidade

