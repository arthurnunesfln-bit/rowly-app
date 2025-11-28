# 🎯 Setup SessionManager - ChallengeSelectionScene

## 📋 **Passo a Passo:**

### **1. Setup Global (uma vez)**
- Adicionar `SessionManager` em qualquer cena (ex: `LoginScene`)
- Configurar no Inspector:
  - `timeoutDuration`: 300f (5 minutos)
  - `warningDuration`: 30f (30 segundos)
  - `enableTimeout`: true
  - `showDebugLogs`: true

### **2. Setup ChallengeSelectionScene**

#### **2.1 Criar UI Elements:**
```
Canvas
└── SessionUI (GameObject)
    ├── EndSessionButton (Button)
    │   └── Text: "Encerrar Sessão"
    └── TimeoutWarningPanel (GameObject)
        ├── Background (Image)
        ├── WarningText (Text): "Sessão expirará em:"
        ├── CountdownText (Text): "30"
        └── CancelButton (Button)
            └── Text: "Continuar"
```

#### **2.2 Configurar SessionUI:**
- Adicionar script `SessionUI` no GameObject `SessionUI`
- Arrastar referências no Inspector:
  - `endSessionButton`: EndSessionButton
  - `timeoutWarningPanel`: TimeoutWarningPanel  
  - `timeoutCountdownText`: CountdownText
  - `cancelTimeoutButton`: CancelButton
- Configurar:
  - `showEndSessionButton`: true
  - `showTimeoutWarning`: true

#### **2.3 Posicionamento Sugerido:**
- **EndSessionButton**: Canto superior direito
- **TimeoutWarningPanel**: Centro da tela (overlay)
- **CountdownText**: Grande, visível
- **CancelButton**: Dentro do painel de warning

### **3. Comportamento Esperado:**

#### **Normal:**
- Botão "Encerrar Sessão" visível no canto
- Usuário pode clicar para encerrar manualmente

#### **Timeout (5min inativo):**
- Warning aparece: "Sessão expirará em: 30"
- Contador regressivo: 30, 29, 28...
- Botão "Continuar" para cancelar
- Se não cancelar: auto-logout

#### **Atividade:**
- Qualquer toque/teclado reseta timer
- Warning desaparece se ativo

### **4. Teste:**
1. **Login** → ChallengeSelectionScene
2. **Aguardar 4m30s** → Warning aparece
3. **Tocar tela** → Warning desaparece
4. **Aguardar 5min** → Auto-logout
5. **Clicar "Encerrar"** → Manual logout

## ✅ **Resultado:**
- Controle de sessão global
- UI específica na ChallengeSelectionScene
- Timeout automático de 5 minutos
- Botão manual para encerrar
- Warning visual antes do timeout
