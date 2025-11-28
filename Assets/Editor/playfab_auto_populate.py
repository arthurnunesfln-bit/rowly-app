#!/usr/bin/env python3
"""
Script Python para popular PlayFab automaticamente
Lê o arquivo .txt gerado pelo RankingDebugWindow e executa as requisições
"""

import requests
import json
import time
import os
import sys
from pathlib import Path

# ===== CONFIGURAÇÃO =====
PLAYFAB_TITLE_ID = "18839C"  # Seu Title ID
SECRET_KEY = "1CQ3WMZ9WNDXOB7RKME5CRBUX3YBGEYE9TIZ1UXQG6QNBQJMK8"  # Cole sua Secret Key aqui
BASE_URL = f"https://{PLAYFAB_TITLE_ID}.playfabapi.com"

# Pasta onde estão os arquivos gerados
SCRIPT_DIR = Path(__file__).parent
DEBUG_DIR = SCRIPT_DIR / "output"  # Pasta onde o RankingDebugWindow salva os arquivos

def find_latest_script():
    """Encontra o arquivo .txt mais recente gerado pelo RankingDebugWindow"""
    try:
        # Procurar na pasta Assets/REMO_Debug (onde o RankingDebugWindow salva)
        debug_path = SCRIPT_DIR.parent / "REMO_Debug"
        if not debug_path.exists():
            debug_path = SCRIPT_DIR.parent.parent / "REMO_Debug"
        
        if debug_path.exists():
            txt_files = list(debug_path.glob("PlayFab_Populate_Script_*.txt"))
            if txt_files:
                # Retornar o mais recente
                latest_file = max(txt_files, key=os.path.getctime)
                return latest_file
        
        # Fallback: procurar em outras pastas
        for folder in [SCRIPT_DIR, SCRIPT_DIR.parent]:
            txt_files = list(folder.glob("PlayFab_Populate_Script_*.txt"))
            if txt_files:
                latest_file = max(txt_files, key=os.path.getctime)
                return latest_file
        
        return None
    except Exception as e:
        print(f"❌ Erro ao procurar arquivos: {e}")
        return None

def parse_script_file(file_path):
    """Analisa o arquivo .txt e extrai as requisições"""
    requests_data = []

    try:
        with open(file_path, 'r', encoding='utf-8') as file:
            lines = [ln.rstrip('\n') for ln in file]

        in_request_block = False
        collecting_json = False
        json_lines = []
        brace_count = 0
        pending_display_name = None

        for line in lines:
            stripped = line.strip()

            # Captura comentário com nome do player
            if stripped.startswith('// Player:'):
                try:
                    pending_display_name = stripped.split(':', 1)[1].strip()
                    if ' (' in pending_display_name:
                        pending_display_name = pending_display_name.split(' (', 1)[0].strip()
                except Exception:
                    pending_display_name = None

            # Início de um bloco de requisição
            if stripped.startswith('POST /Admin/UpdatePlayerStatistic'):
                in_request_block = True
                collecting_json = False
                json_lines = []
                brace_count = 0
                continue

            if in_request_block:
                # Detecta início do JSON
                if not collecting_json and stripped.startswith('{'):
                    collecting_json = True
                    json_lines = [stripped]
                    brace_count = stripped.count('{') - stripped.count('}')
                    # Se já fechou no mesmo line
                    if brace_count == 0:
                        try:
                            request_data = json.loads('\n'.join(json_lines))
                            if pending_display_name:
                                request_data['DisplayName'] = pending_display_name
                            requests_data.append(request_data)
                            print(f"✅ Requisição encontrada: {request_data.get('PlayFabId', 'Unknown')}")
                        except json.JSONDecodeError as e:
                            print(f"⚠️ Erro ao parsear JSON: {e}")
                        in_request_block = False
                        collecting_json = False
                        json_lines = []
                        pending_display_name = None
                    continue

                # Coleta linhas JSON até fechar todas as chaves
                if collecting_json:
                    if not (len(json_lines) == 1 and json_lines[0] == stripped):
                        json_lines.append(stripped)
                    brace_count += stripped.count('{') - stripped.count('}')

                    if brace_count <= 0:
                        # Final do JSON
                        try:
                            request_data = json.loads('\n'.join(json_lines))
                            if pending_display_name:
                                request_data['DisplayName'] = pending_display_name
                            requests_data.append(request_data)
                            print(f"✅ Requisição encontrada: {request_data.get('PlayFabId', 'Unknown')}")
                        except json.JSONDecodeError as e:
                            print(f"⚠️ Erro ao parsear JSON: {e}")
                        in_request_block = False
                        collecting_json = False
                        json_lines = []
                        pending_display_name = None

    except Exception as e:
        print(f"❌ Erro ao ler arquivo: {e}")

    return requests_data

def server_login_with_custom_id(custom_id):
    """Cria/recupera um usuário usando Server API (CustomId) e retorna PlayFabId"""
    url = f"{BASE_URL}/Server/LoginWithServerCustomId"
    headers = {"Content-Type": "application/json", "X-SecretKey": SECRET_KEY}
    data = {"ServerCustomId": custom_id, "CreateAccount": True, "TitleId": PLAYFAB_TITLE_ID}
    try:
        resp = requests.post(url, headers=headers, json=data)
        if resp.status_code == 200:
            return resp.json().get("data", {}).get("PlayFabId")
        print(f"❌ Login falhou ({custom_id}): {resp.status_code} {resp.text}")
        return None
    except Exception as e:
        print(f"❌ Erro no login: {e}")
        return None

def server_update_player_statistics(playfab_id, statistic_name, value_ms):
    """Atualiza estatística via Server API para um PlayFabId"""
    url = f"{BASE_URL}/Server/UpdatePlayerStatistics"
    headers = {"Content-Type": "application/json", "X-SecretKey": SECRET_KEY}
    data = {"PlayFabId": playfab_id, "Statistics": [{"StatisticName": statistic_name, "Value": value_ms}]}
    try:
        resp = requests.post(url, headers=headers, json=data)
        if resp.status_code == 200:
            print(f"✅ {playfab_id}: {statistic_name} = {value_ms}ms")
            return True
        print(f"❌ Erro Update ({playfab_id}): {resp.status_code} {resp.text}")
        return False
    except Exception as e:
        print(f"❌ Erro Update: {e}")
        return False

def main():
    """Função principal"""
    print("🐍 Script Python para Popular PlayFab")
    print("=" * 50)
    
    # Verificar configuração
    if SECRET_KEY == "SUA_SECRET_KEY_AQUI":
        print("❌ ERRO: Configure sua Secret Key no script!")
        print("1. Acesse PlayFab Dashboard → Settings → API Keys")
        print("2. Crie uma nova Secret Key")
        print("3. Cole no script na variável SECRET_KEY")
        input("Pressione Enter para sair...")
        return
    
    # Encontrar arquivo mais recente
    print("🔍 Procurando arquivo .txt gerado pelo RankingDebugWindow...")
    script_file = find_latest_script()
    
    if not script_file:
        print("❌ Nenhum arquivo PlayFab_Populate_Script_*.txt encontrado!")
        print("💡 Execute primeiro o RankingDebugWindow e clique em 'Popular PlayFab com Players Fake'")
        input("Pressione Enter para sair...")
        return
    
    print(f"📁 Arquivo encontrado: {script_file}")
    
    # Parsear arquivo
    print("📖 Analisando arquivo...")
    requests_data = parse_script_file(script_file)
    
    if not requests_data:
        print("❌ Nenhuma requisição válida encontrada no arquivo!")
        input("Pressione Enter para sair...")
        return
    
    print(f"📊 {len(requests_data)} requisições encontradas")
    print()
    
    # Confirmar execução
    print(f"🎯 Title ID: {PLAYFAB_TITLE_ID}")
    print(f"📤 Executando {len(requests_data)} requisições via Server API...")
    print()
    
    confirm = input("⚠️ Continuar? (s/n): ").lower().strip()
    if confirm != 's' and confirm != 'sim':
        print("❌ Cancelado pelo usuário")
        return
    
    # Executar requisições
    print("🚀 Iniciando envio...")
    print("-" * 50)
    
    success_count = 0
    total_count = len(requests_data)
    
    for i, request_data in enumerate(requests_data, 1):
        # O arquivo contém PlayFabId, StatisticName, Value.
        # Usaremos o PlayFabId como CustomId para login no Server API.
        custom_id = request_data.get('PlayFabId')
        statistic_name = request_data.get('StatisticName')
        value_ms = request_data.get('Value')
        display_name = request_data.get('DisplayName')

        print(f"[{i}/{total_count}] {custom_id} → login...")
        pfid = server_login_with_custom_id(custom_id)
        if not pfid:
            continue
        # Define display name se veio do arquivo
        if display_name:
            try:
                headers = {"Content-Type": "application/json", "X-SecretKey": SECRET_KEY}
                # Usar Admin API para garantir permissão na atualização do display name
                url = f"{BASE_URL}/Admin/UpdateUserTitleDisplayName"
                data = {"PlayFabId": pfid, "DisplayName": display_name}
                r = requests.post(url, headers=headers, json=data)
                if r.status_code != 200:
                    print(f"⚠️ Falha ao definir nome ({pfid}): {r.status_code} {r.text}")
            except Exception as e:
                print(f"⚠️ Erro ao definir nome: {e}")
        if server_update_player_statistics(pfid, statistic_name, value_ms):
            success_count += 1
        
        # Pequeno delay para evitar rate limiting
        time.sleep(0.1)
    
    print("-" * 50)
    print(f"🎯 Concluído! {success_count}/{total_count} requisições enviadas com sucesso.")
    
    if success_count == total_count:
        print("🎉 Todos os dados foram enviados! Verifique o ranking no PlayFab Dashboard.")
    else:
        print("⚠️ Algumas requisições falharam. Verifique os erros acima.")
    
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

