#!/usr/bin/env python3
"""
Script para popular PlayFab com dados da seed
Execute: python populate_playfab.py
"""

import requests
import json
import time

# ===== CONFIGURAÇÃO =====
PLAYFAB_TITLE_ID = "18839C"  # Seu Title ID
SECRET_KEY = "SUA_SECRET_KEY_AQUI"  # Cole sua Secret Key aqui
BASE_URL = f"https://{PLAYFAB_TITLE_ID}.playfabapi.com"

# ===== DADOS DA SEED =====
# Estes dados são gerados automaticamente pelo RankingDebugWindow
# Copie e cole aqui os dados que aparecem no console

seed_data = [
    # 100m
    {"player": "Ana", "time": 36.2, "distance": 100},
    {"player": "Bruno", "time": 37.4, "distance": 100},
    {"player": "Carla", "time": 38.6, "distance": 100},
    {"player": "Diego", "time": 39.8, "distance": 100},
    {"player": "Elisa", "time": 40.7, "distance": 100},
    
    # 250m
    {"player": "Karen", "time": 110.8, "distance": 250},
    {"player": "Leo", "time": 113.6, "distance": 250},
    {"player": "Mari", "time": 116.4, "distance": 250},
    {"player": "Nuno", "time": 119.1, "distance": 250},
    {"player": "Olivia", "time": 121.9, "distance": 250},
    
    # 500m
    {"player": "Paulo", "time": 200.5, "distance": 500},
    {"player": "Queila", "time": 205.2, "distance": 500},
    {"player": "Rafa", "time": 210.8, "distance": 500},
    {"player": "Sara", "time": 215.3, "distance": 500},
    {"player": "Tomas", "time": 220.1, "distance": 500},
]

def get_statistic_name(distance):
    """Retorna o nome da estatística baseado na distância"""
    return f"Criarte_BestTime_{distance}"

def create_fake_player_id(player_name, distance):
    """Cria um ID único para o player fake"""
    return f"fake_{player_name.lower()}_{distance}"

def update_player_statistic(player_id, statistic_name, value):
    """Atualiza a estatística de um player"""
    url = f"{BASE_URL}/Admin/UpdatePlayerStatistic"
    
    headers = {
        "Content-Type": "application/json",
        "X-SecretKey": SECRET_KEY
    }
    
    data = {
        "PlayFabId": player_id,
        "StatisticName": statistic_name,
        "Value": value
    }
    
    try:
        response = requests.post(url, headers=headers, json=data)
        
        if response.status_code == 200:
            print(f"✅ {player_id}: {statistic_name} = {value}ms")
            return True
        else:
            print(f"❌ Erro {response.status_code}: {response.text}")
            return False
            
    except Exception as e:
        print(f"❌ Erro na requisição: {e}")
        return False

def main():
    """Função principal"""
    print("🚀 Iniciando população do PlayFab...")
    print(f"📊 Total de entradas: {len(seed_data)}")
    print(f"🎯 Title ID: {PLAYFAB_TITLE_ID}")
    print()
    
    if SECRET_KEY == "SUA_SECRET_KEY_AQUI":
        print("❌ ERRO: Configure sua Secret Key no script!")
        print("1. Acesse PlayFab Dashboard → Settings → API Keys")
        print("2. Crie uma nova Secret Key")
        print("3. Cole no script na variável SECRET_KEY")
        return
    
    success_count = 0
    total_count = len(seed_data)
    
    for entry in seed_data:
        player_id = create_fake_player_id(entry["player"], entry["distance"])
        statistic_name = get_statistic_name(entry["distance"])
        value_ms = int(entry["time"] * 1000)  # Converter para milissegundos
        
        print(f"📤 Enviando {entry['player']} ({entry['time']}s) para {entry['distance']}m...")
        
        if update_player_statistic(player_id, statistic_name, value_ms):
            success_count += 1
        
        # Pequeno delay para evitar rate limiting
        time.sleep(0.1)
    
    print()
    print(f"🎯 Concluído! {success_count}/{total_count} entradas enviadas com sucesso.")
    
    if success_count == total_count:
        print("🎉 Todos os dados foram enviados! Verifique o ranking no PlayFab Dashboard.")
    else:
        print("⚠️ Alguns dados falharam. Verifique os erros acima.")

if __name__ == "__main__":
    main()

