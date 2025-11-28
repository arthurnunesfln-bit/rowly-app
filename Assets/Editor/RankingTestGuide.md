# 🧪 Guia de Testes - Ranking Local/Online

## 📋 **Cenários de Teste**

### **1. Teste de Conectividade PlayFab**
- [ ] **Online**: Verificar se conecta ao PlayFab
- [ ] **Offline**: Simular desconexão (desligar internet)
- [ ] **Reconexão**: Reconectar após perda de conexão

### **2. Teste de Sincronização de Scores**
- [ ] **Primeira vez**: Jogador novo envia score
- [ ] **Melhorar tempo**: Jogador melhora seu próprio tempo
- [ ] **Piorar tempo**: Jogador piora tempo (não deve atualizar)
- [ ] **Conflito**: Enviar score offline, depois online

### **3. Teste de Cache Local**
- [ ] **Cache válido**: Usar dados salvos quando online
- [ ] **Cache expirado**: Limpar cache e baixar novamente
- [ ] **Cache corrompido**: Simular dados inválidos no cache

### **4. Teste de Rankings Múltiplos**
- [ ] **100m, 250m, 500m**: Verificar cada distância
- [ ] **Academia vs Global**: Comparar rankings diferentes
- [ ] **Limite de entradas**: Verificar top 10/50

### **5. Teste de Dados de Jogadores**
- [ ] **Nomes corretos**: Verificar se nomes aparecem
- [ ] **Avatars**: Verificar se avatars carregam
- [ ] **Dados de seed**: Verificar jogadores fake

---

## 🛠️ **Ferramentas de Teste**

### **RankingDebugWindow**
1. **Limpar cache**: "Limpar Base (ranking + flag)"
2. **Popular seed**: "Aplicar Seed (limpar & popular)"
3. **Baixar online**: "Baixar (Academia)" / "Baixar (Global)"
4. **Exportar dados**: "Exportar Ranking + Ghosts"

### **PlayFab Dashboard**
1. **Statistics**: Verificar `Criarte_BestTime_100/250/500`
2. **Leaderboards**: Ver ranking completo
3. **Players**: Ver dados de jogadores específicos

---

## 🔄 **Fluxo de Teste Recomendado**

### **Fase 1: Setup Inicial**
```
1. Limpar tudo (PlayerPrefs.DeleteAll)
2. Popular com seed local
3. Verificar ranking local funcionando
4. Conectar ao PlayFab
5. Popular PlayFab com players fake
```

### **Fase 2: Teste Online**
```
1. Baixar ranking do PlayFab
2. Verificar se nomes aparecem corretamente
3. Enviar score real
4. Verificar se aparece no ranking
5. Melhorar tempo e verificar atualização
```

### **Fase 3: Teste Offline**
```
1. Desconectar internet
2. Enviar scores offline
3. Verificar cache local
4. Reconectar internet
5. Verificar sincronização
```

### **Fase 4: Teste de Edge Cases**
```
1. Scores muito altos/baixos
2. Nomes com caracteres especiais
3. Múltiplos jogadores simultâneos
4. Cache corrompido
5. Estatísticas inexistentes
```

---

## 🚨 **Pontos de Atenção**

### **Problemas Comuns**
- **Nomes não aparecem**: Verificar displayName no PlayFab
- **Scores duplicados**: Verificar agregação (Min)
- **Cache não atualiza**: Limpar PlayerPrefs
- **Conectividade falha**: Verificar Title ID e Secret Key

### **Logs Importantes**
```
[PlayFab] ✅ Score enviado com sucesso
[PlayFab] ❌ Erro ao enviar score
[RankingDebug] Cache expirado removido
[RankingDebug] Ranking carregado: X jogadores
```

---

## 📊 **Checklist de Validação**

### **✅ Funcionalidades Básicas**
- [ ] Ranking local funciona offline
- [ ] Ranking online baixa corretamente
- [ ] Scores são enviados para PlayFab
- [ ] Nomes de jogadores aparecem
- [ ] Avatars carregam corretamente

### **✅ Funcionalidades Avançadas**
- [ ] Cache funciona corretamente
- [ ] Reconexão automática
- [ ] Sincronização de scores
- [ ] Rankings múltiplos (100/250/500m)
- [ ] Academia vs Global

### **✅ Edge Cases**
- [ ] Desconexão durante envio
- [ ] Scores inválidos
- [ ] Cache corrompido
- [ ] Dados de seed
- [ ] Performance com muitos jogadores

---

## 🔧 **Comandos de Teste Rápido**

### **Limpar e Resetar**
```csharp
// No RankingDebugWindow
PlayerPrefs.DeleteAll(); // Limpar tudo
ClearRankingKeys();      // Limpar rankings
ApplySeed(seed);         // Popular com seed
```

### **Verificar Estado**
```csharp
// No Console
Debug.Log($"PlayFab conectado: {playFabManager.IsLoggedIn}");
Debug.Log($"Academy: {playFabManager.CurrentAcademy?.academyId}");
Debug.Log($"Player: {playFabManager.CurrentPlayerName}");
```

### **Forçar Sincronização**
```csharp
// No RankingDebugWindow
playFabManager.ForceReconnect();
playFabManager.GetAcademyLeaderboard(500, 50, OnSuccess, OnError);
```

---

## 📈 **Métricas de Sucesso**

- **Conectividade**: 100% de sucesso na conexão
- **Sincronização**: < 2 segundos para enviar score
- **Cache**: < 1 segundo para carregar ranking local
- **Dados**: 100% dos nomes e avatars corretos
- **Performance**: < 5 segundos para baixar ranking online

---

## 🚀 **Próximos Passos**

1. **Execute os testes** na ordem recomendada
2. **Documente problemas** encontrados
3. **Valide métricas** de performance
4. **Teste em dispositivos** diferentes
5. **Simule cenários** de produção
