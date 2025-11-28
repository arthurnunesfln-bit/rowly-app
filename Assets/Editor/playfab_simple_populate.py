#!/usr/bin/env python3
"""
Script Python SIMPLES para popular PlayFab
Não depende de arquivos .txt, tem os dados hardcoded
"""

import requests
import json
import time

# ===== CONFIGURAÇÃO =====
PLAYFAB_TITLE_ID = "18839C"  # Seu Title ID
SECRET_KEY = "SUA_SECRET_KEY_AQUI"  # Cole sua Secret Key aqui
BASE_URL = f"https://{PLAYFAB_TITLE_ID}.playfabapi.com"

# ===== DADOS DA SEED (copiados do RankingSeed) =====
seed_data = [
    # 100m
    {"player": "Ana", "time": 36.2, "distance": 100},
    {"player": "Bruno", "time": 37.4, "distance": 100},
    {"player": "Carla", "time": 38.6, "distance": 100},
    {"player": "Diego", "time": 39.8, "distance": 100},
    {"player": "Elisa", "time": 40.7, "distance": 100},
    {"player": "Felipe", "time": 41.3, "distance": 100},
    {"player": "Gi", "time": 42.1, "distance": 100},
    {"player": "Hugo", "time": 43.0, "distance": 100},
    {"player": "Isabela", "time": 44.2, "distance": 100},
    {"player": "Joao", "time": 45.0, "distance": 100},
    
    # 250m
    {"player": "Karen", "time": 110.8, "distance": 250},
    {"player": "Leo", "time": 113.6, "distance": 250},
    {"player": "Mari", "time": 116.4, "distance": 250},
    {"player": "Nuno", "time": 119.1, "distance": 250},
    {"player": "Olivia", "time": 121.9, "distance": 250},
    {"player": "Paulo", "time": 124.7, "distance": 250},
    {"player": "Queila", "time": 127.2, "distance": 250},
    {"player": "Rafa", "time": 129.5, "distance": 250},
    {"player": "Sara", "time": 132.1, "distance": 250},
    {"player": "Tomas", "time": 134.8, "distance": 250},
    
    # 500m
    {"player": "Ulisses", "time": 200.5, "distance": 500},
    {"player": "Vera", "time": 205.2, "distance": 500},
    {"player": "Wagner", "time": 210.8, "distance": 500},
    {"player": "Xana", "time": 215.3, "distance": 500},
    {"player": "Yuri", "time": 220.1, "distance": 500},
    {"player": "Zeca", "time": 225.7, "distance": 500},
    {"player": "Alice", "time": 230.4, "distance": 500},
    {"player": "Bob", "time": 235.9, "distance": 500},
    {"player": "Carol", "time": 241.2, "distance": 500},
    {"player": "David", "time": 246.8, "distance": 500},
]

def get_statistic_name(distance):
    """Retorna o nome da estatística baseado na distância"""
    return f"Criarte_BestTime_{distance}"

def create_fake_custom_id(player_name, distance):
    """Cria um CustomId único para o player fake (Server API criará/recuperará o usuário)"""
    return f"seed_{player_name.lower()}_{distance}"

def server_login_with_custom_id(custom_id):
    """Cria/recupera um usuário usando Server API (CustomId) e retorna PlayFabId"""
    url = f"{BASE_URL}/Server/LoginWithServerCustomId"
    headers = {
        "Content-Type": "application/json",
        "X-SecretKey": SECRET_KEY
    }
    data = {
        "ServerCustomId": custom_id,
        "CreateAccount": True,
        "TitleId": PLAYFAB_TITLE_ID
    }
    try:
        resp = requests.post(url, headers=headers, json=data)
        if resp.status_code == 200:
            j = resp.json()
            return j.get("data", {}).get("PlayFabId")
        else:
            print(f"❌ Login falhou ({custom_id}): {resp.status_code} {resp.text}")
            return None
    except Exception as e:
        print(f"❌ Erro no login: {e}")
        return None

def server_update_player_statistics(playfab_id, statistic_name, value_ms):
    """Atualiza estatísticas via Server API para um PlayFabId"""
    url = f"{BASE_URL}/Server/UpdatePlayerStatistics"
    headers = {
        "Content-Type": "application/json",
        "X-SecretKey": SECRET_KEY
    }
    data = {
        "PlayFabId": playfab_id,
        "Statistics": [
            {"StatisticName": statistic_name, "Value": value_ms}
        ]
    }
    try:
        resp = requests.post(url, headers=headers, json=data)
        if resp.status_code == 200:
            print(f"✅ {playfab_id}: {statistic_name} = {value_ms}ms")
            return True
        else:
            print(f"❌ Erro Update ({playfab_id}): {resp.status_code} {resp.text}")
            return False
    except Exception as e:
        print(f"❌ Erro Update: {e}")
        return False

def main():
    """Função principal"""
    print("🐍 Script Python SIMPLES para Popular PlayFab")
    print("=" * 60)
    print(f"🎯 Title ID: {PLAYFAB_TITLE_ID}")
    print(f"📊 Total de entradas: {len(seed_data)}")
    print()
    
    # Verificar configuração
    if SECRET_KEY == "SUA_SECRET_KEY_AQUI":
        print("❌ ERRO: Configure sua Secret Key no script!")
        print()
        print("📋 INSTRUÇÕES:")
        print("1. Acesse PlayFab Dashboard → Settings → API Keys")
        print("2. Crie uma nova Secret Key")
        print("3. Cole no script na variável SECRET_KEY (linha 7)")
        print("4. Execute novamente: python playfab_simple_populate.py")
        print()
        input("Pressione Enter para sair...")
        return
    
    # Mostrar estatísticas que serão criadas
    print("📋 Estatísticas que serão populadas:")
    distances = set(entry["distance"] for entry in seed_data)
    for distance in sorted(distances):
        count = sum(1 for entry in seed_data if entry["distance"] == distance)
        statistic_name = get_statistic_name(distance)
        print(f"  - {statistic_name} ({count} entradas)")
    print()
    
    # Confirmar execução
    confirm = input("⚠️ Continuar com o envio? (s/n): ").lower().strip()
    if confirm != 's' and confirm != 'sim':
        print("❌ Cancelado pelo usuário")
        return
    
    print()
    print("🚀 Iniciando envio...")
    print("-" * 60)
    
    success_count = 0
    total_count = len(seed_data)
    
    for i, entry in enumerate(seed_data, 1):
        custom_id = create_fake_custom_id(entry["player"], entry["distance"])
        statistic_name = get_statistic_name(entry["distance"])
        value_ms = int(entry["time"] * 1000)

        print(f"[{i:2d}/{total_count}] {entry['player']} ({entry['distance']}m) → login...")
        playfab_id = server_login_with_custom_id(custom_id)
        if not playfab_id:
            continue
        print(f"   ID: {playfab_id} → enviando {statistic_name}={value_ms}ms")
        if server_update_player_statistics(playfab_id, statistic_name, value_ms):
            success_count += 1
        
        # Pequeno delay para evitar rate limiting
        time.sleep(0.1)
    
    print("-" * 60)
    print(f"🎯 Concluído! {success_count}/{total_count} entradas enviadas com sucesso.")
    
    if success_count == total_count:
        print("🎉 Todos os dados foram enviados!")
        print("🔗 Verifique o ranking no PlayFab Dashboard:")
        print("   https://developer.playfab.com/en-us/projects")
    else:
        print("⚠️ Algumas entradas falharam. Verifique os erros acima.")
    
    print()
    input("Pressione Enter para sair...")

if __name__ == "__main__":
    try:
        main()
    except KeyboardInterrupt:
        print("\n❌ Cancelado pelo usuário")
    except Exception as e:
        print(f"\n❌ Erro inesperado: {e}")
        input("Pressione Enter para sair...")

