using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PM5BLEConnector : MonoBehaviour
{
    public static PM5BLEConnector Instance;
    public enum BluetoothPluginType
    {
        Mock,
        Real
    }
    [SerializeField]
    private BluetoothPluginType bluetoothPluginToUse = BluetoothPluginType.Mock;
    
    // ✅ NOVO: Propriedade para verificar se está em modo mock
    public bool IsMockMode => _bluetoothLE is MockBLEPlugin;

    public TextMeshProUGUI statusText;

    private IBluetoothLEPlugin _bluetoothLE;
    private PM5DataParser _pm5DataParser;

    // --- UUIDs do Concept2 PM5 (Base UUID + Sufixos das caracter�sticas) ---
    // O C2_BASE_UUID � 'CE06XXXX-43E5-11E4-916C-0800200C9A66'
    // O 'XXXX' � substitu�do pelos sufixos espec�ficos de servi�o/caracter�stica.
    private const string C2_BASE_UUID = "CE06XXXX-43E5-11E4-916C-0800200C9A66";
    private const string C2_ROWING_SERVICE_UUID_SUFFIX = "0030"; // Servi�o Principal de Remada
    private const string C2_GENERAL_STATUS_CHAR_UUID_SUFFIX = "0031"; // Caracter�stica de Status Geral
    private const string C2_ADDITIONAL_STATUS1_CHAR_UUID_SUFFIX = "0032"; // Caracter�stica de Status Adicional 1
    private const string C2_ADDITIONAL_STATUS2_CHAR_UUID_SUFFIX = "0033"; // Caracter�stica de Status Adicional 2
    private const string C2_SAMPLE_RATE_CHAR_UUID_SUFFIX = "0034"; // Caracter�stica para definir a taxa de amostragem (opcional)

    private string _pm5ServiceUUID;
    private string _generalStatusCharUUID;
    private string _additionalStatus1CharUUID;
    private string _additionalStatus2CharUUID;
    private string _sampleRateCharUUID;

    private string _discoveredPM5DeviceId;
    private string _discoveredPM5DeviceName;

    // Fila para gerenciar inscri��es sequenciais
    private Queue<Tuple<string, string, Action<byte[]>>> _subscriptionQueue = new Queue<Tuple<string, string, Action<byte[]>>>();

    // Atraso entre as tentativas de inscri��o (em segundos)
    [SerializeField] private float _subscriptionDelay = 0.6f;

    public event Action OnDeviceDiscovered;
    public event Action OnDeviceConnected;
    public event Action OnDeviceDisconnected;
    public event Action<GeneralStatusData, AdditionalStatus1Data, AdditionalStatus2Data> OnValuesChanged;

    public GeneralStatusData generalStatusData;
    public AdditionalStatus1Data additionalStatus1Data;
    public AdditionalStatus2Data additionalStatus2Data;

    void Awake()
    {
        InitializeSingleton();
        InitializeParsersAndPlugins();
        ConfigureUUIDs();
        SetupBluetoothCallbacks();

        Application.logMessageReceived += OnLogMessageReceived;
    }

    private void InitializeSingleton()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            if (SceneManager.GetActiveScene().buildIndex != 0)
            {
                AutoConnect();
            }
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void AutoConnect()
    {
        Invoke(nameof(StartScan), 1f);
        Invoke(nameof(ConnectToPM5), 2f);
    }

    private void InitializeParsersAndPlugins()
    {
        _pm5DataParser = new PM5DataParser();
        InitializeBluetoothPlugin();
    }

    private void InitializeBluetoothPlugin()
    {
        switch (bluetoothPluginToUse)
        {
            case BluetoothPluginType.Mock:
                _bluetoothLE = new MockBLEPlugin();
                UpdateUIStatus("[BLE] Usando " + _bluetoothLE.GetType().Name + ".");
                break;
            case BluetoothPluginType.Real:
                _bluetoothLE = new ShatalmicBLEPlugin();
                UpdateUIStatus("[BLE] Usando " + _bluetoothLE.GetType().Name + ".");
                break;
            default:
                UpdateUIStatus("[BLE] Tipo de plugin Bluetooth n�o reconhecido. Usando Mock por padr�o.");
                _bluetoothLE = new MockBLEPlugin();
                break;
        }
        _bluetoothLE.InitializeBluetooth();
    }

    private void ConfigureUUIDs()
    {
        _pm5ServiceUUID = C2_BASE_UUID.Replace("XXXX", C2_ROWING_SERVICE_UUID_SUFFIX);
        _generalStatusCharUUID = C2_BASE_UUID.Replace("XXXX", C2_GENERAL_STATUS_CHAR_UUID_SUFFIX);
        _additionalStatus1CharUUID = C2_BASE_UUID.Replace("XXXX", C2_ADDITIONAL_STATUS1_CHAR_UUID_SUFFIX);
        _additionalStatus2CharUUID = C2_BASE_UUID.Replace("XXXX", C2_ADDITIONAL_STATUS2_CHAR_UUID_SUFFIX);
        _sampleRateCharUUID = C2_BASE_UUID.Replace("XXXX", C2_SAMPLE_RATE_CHAR_UUID_SUFFIX);
    }

    private void SetupBluetoothCallbacks()
    {
        _bluetoothLE.OnDeviceDiscovered += OnDiscovered;
        _bluetoothLE.OnConnected += OnConnected;
        _bluetoothLE.OnDisconnected += OnDisconnected;
        _bluetoothLE.OnCharacteristicValueChange += OnCharacteristicValueChange;
        _bluetoothLE.OnCharacteristicSubscribed += OnCharacteristicSubscribed;
        _bluetoothLE.OnCharacteristicSubscriptionFailed += OnCharacteristicSubscriptionFailed;
    }

    private void UpdateUIStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = $"Status: {message}";
        }
    }

    private void ClearDisplayData()
    {
        _bluetoothLE?.ResetSimulation();
    }

    public void StartScan()
    {
        UpdateUIStatus("[BLE] Escaneando dispositivos...");
        _discoveredPM5DeviceId = null;
        // Inicia o escaneamento, procurando pelo UUID do servi�o de remada do PM5
        _bluetoothLE.ScanForDevices(new string[] { _pm5ServiceUUID });
        AudioController.Instance.PlaySFX("connect",0.2f);
    }

    private void OnDiscovered(string deviceId, string deviceName)
    {
        _discoveredPM5DeviceId = deviceId;
        _discoveredPM5DeviceName = deviceName;
        UpdateUIStatus($"[BLE] PM5 encontrado: {deviceName}");
        _bluetoothLE.StopScan();
        OnDeviceDiscovered?.Invoke();
        AudioController.Instance.PlaySFX("connect", 0.2f);
    }

    public void ConnectToPM5()
    {
        if (!string.IsNullOrEmpty(_discoveredPM5DeviceId))
        {
            UpdateUIStatus($"[BLE] Conectando a {_discoveredPM5DeviceName}...");
            _bluetoothLE.ConnectToDevice(_discoveredPM5DeviceId);
        }
        else
        {
            UpdateUIStatus("[BLE] Nenhum PM5 encontrado para conectar.");
        }
    }

    private void OnConnected(string deviceId)
    {
        UpdateUIStatus($"[BLE] Conectado ao PM5: {_discoveredPM5DeviceName}");

        _subscriptionQueue.Clear();

        _subscriptionQueue.Enqueue(Tuple.Create(_pm5ServiceUUID, _generalStatusCharUUID, new Action<byte[]>(data =>
        {
            generalStatusData = _pm5DataParser.ParseGeneralStatusData(data);
        })));
        _subscriptionQueue.Enqueue(Tuple.Create(_pm5ServiceUUID, _additionalStatus1CharUUID, new Action<byte[]>(data =>
        {
            additionalStatus1Data = _pm5DataParser.ParseAdditionalStatus1Data(data);
        })));
        _subscriptionQueue.Enqueue(Tuple.Create(_pm5ServiceUUID, _additionalStatus2CharUUID, new Action<byte[]>(data =>
        {
            additionalStatus2Data = _pm5DataParser.ParseAdditionalStatus2Data(data);
        })));

        ProcessSubscriptionQueue();

        // Inicia a simula��o de dados mock se estiver usando o MockBluetoothLEPlugin
        if (_bluetoothLE is MockBLEPlugin)
        {
            StartDataSimulation();
        }

        OnDeviceConnected?.Invoke();

        // Opcional: Voc� pode querer definir a taxa de amostragem das notifica��es.
        // O valor '2' corresponde a 250ms (ver Tabela 14, caracter�stica 0x0034).
        // byte[] sampleRateData = { 2 };
        // _bluetoothLE.WriteCharacteristic(deviceId, _pm5ServiceUUID, _sampleRateCharUUID, sampleRateData, false);
        AudioController.Instance.PlaySFX("plug_in", 0.2f);
    }

    public void DisconnectFromPM5()
    {
        if (!string.IsNullOrEmpty(_discoveredPM5DeviceId))
        {
            UpdateUIStatus($"[BLE] Desconectando de {_discoveredPM5DeviceName}...");
            _bluetoothLE.DisconnectFromDevice(_discoveredPM5DeviceId);
        }
        AudioController.Instance.PlaySFX("disconnect", 0.2f);
    }

    private void OnDisconnected(string deviceId)
    {
        UpdateUIStatus("[BLE] Desconectado.");
        ClearDisplayData();
        _subscriptionQueue.Clear();
        StopDataSimulation();
        CancelInvoke(nameof(ProcessSubscriptionQueue));
        OnDeviceDisconnected?.Invoke();
        AudioController.Instance.PlaySFX("plug_out", 0.2f);
    }

    private void OnCharacteristicSubscribed(string serviceUUID, string characteristicUUID)
    {
        UpdateUIStatus($"[BLE] Inscrito com sucesso na caracter�stica: {characteristicUUID}");
        // Processa a pr�xima inscri��o na fila AP�S UM PEQUENO ATRASO
        Invoke(nameof(ProcessSubscriptionQueue), _subscriptionDelay);
    }

    private void OnCharacteristicSubscriptionFailed(string serviceUUID, string characteristicUUID)
    {
        UpdateUIStatus($"[BLE][ERRO] Falha ao inscrever na caracter�stica {characteristicUUID}");
        // Processa a pr�xima inscri��o na fila, mesmo que esta tenha falhado, AP�S UM PEQUENO ATRASO
        Invoke(nameof(ProcessSubscriptionQueue), _subscriptionDelay);
    }

    private void OnCharacteristicValueChange(string deviceId, string serviceUUID, string characteristicUUID, byte[] data)
    {
        //UnityMainThreadDispatcher.Instance().Enqueue(() =>
        //{
        if (characteristicUUID.Equals(_generalStatusCharUUID, StringComparison.OrdinalIgnoreCase))
        {
            generalStatusData = _pm5DataParser.ParseGeneralStatusData(data);
        }
        else if (characteristicUUID.Equals(_additionalStatus1CharUUID, StringComparison.OrdinalIgnoreCase))
        {
            additionalStatus1Data = _pm5DataParser.ParseAdditionalStatus1Data(data);
        }
        else if (characteristicUUID.Equals(_additionalStatus2CharUUID, StringComparison.OrdinalIgnoreCase))
        {
            additionalStatus2Data = _pm5DataParser.ParseAdditionalStatus2Data(data);
        }

        OnValuesChanged?.Invoke(generalStatusData, additionalStatus1Data, additionalStatus2Data);
        //});
    }

    // Intercepta logs do Debug.Log do Unity
    private void OnLogMessageReceived(string logString, string stackTrace, LogType type)
    {
        // S� exibe mensagens com o prefixo [BLE]
        if (!logString.Contains("[BLE]")) return;

        string prefix = type switch {
            LogType.Warning => "[BLE][WARN] ",
            LogType.Error => "[BLE][ERROR] ",
            _ => "[BLE] "
        };

        UpdateUIStatus(prefix + logString.Replace("[BLE]", "").Trim());
    }


private void ProcessSubscriptionQueue()
    {
        if (_subscriptionQueue.Count > 0)
        {
            // Pega a pr�xima inscri��o da fila
            Tuple<string, string, Action<byte[]>> nextSubscription = _subscriptionQueue.Peek(); // Peek() para n�o remover ainda
            string serviceUUID = nextSubscription.Item1;
            string characteristicUUID = nextSubscription.Item2;
            Action<byte[]> handler = nextSubscription.Item3;

            UpdateUIStatus($"[BLE] Inscrevendo-se em: {characteristicUUID}...");
            // Removemos o item da fila APENAS quando a chamada � feita
            _subscriptionQueue.Dequeue();
            _bluetoothLE.SubscribeToCharacteristic(_discoveredPM5DeviceId, serviceUUID, characteristicUUID, handler, true);
        }
        else
        {
            UpdateUIStatus($"[BLE] Conectado ao PM5: {_discoveredPM5DeviceName}. Todos dados sendo recebidos.");
            SceneManager.LoadScene("2.LoginScene");
        }
    }

    // M�todos para controlar a simula��o de dados mock
    private void StartDataSimulation()
    {
        InvokeRepeating(nameof(SimulateGeneralStatus), 0.1f, MockBLEPlugin.MOCK_DATA_UPDATE_RATE);
        InvokeRepeating(nameof(SimulateAdditionalStatus1), 0.1f, MockBLEPlugin.MOCK_DATA_UPDATE_RATE);
        InvokeRepeating(nameof(SimulateAdditionalStatus2), 0.1f, MockBLEPlugin.MOCK_DATA_UPDATE_RATE);
    }

    private void StopDataSimulation()
    {
        CancelInvoke(nameof(SimulateGeneralStatus));
        CancelInvoke(nameof(SimulateAdditionalStatus1));
        CancelInvoke(nameof(SimulateAdditionalStatus2));
    }

    private void SimulateGeneralStatus()
    {
        (_bluetoothLE as MockBLEPlugin)?.SimulateGeneralStatusDataStep();
    }

    private void SimulateAdditionalStatus1()
    {
        (_bluetoothLE as MockBLEPlugin)?.SimulateAdditionalStatus1DataStep();
    }

    private void SimulateAdditionalStatus2()
    {
        (_bluetoothLE as MockBLEPlugin)?.SimulateAdditionalStatus2DataStep();
    }

    void OnDestroy()
    {
        if (_bluetoothLE != null)
        {
            _bluetoothLE.OnDeviceDiscovered -= OnDiscovered;
            _bluetoothLE.OnConnected -= OnConnected;
            _bluetoothLE.OnDisconnected -= OnDisconnected;
            _bluetoothLE.OnCharacteristicValueChange -= OnCharacteristicValueChange;
            _bluetoothLE.OnCharacteristicSubscribed -= OnCharacteristicSubscribed;
            _bluetoothLE.OnCharacteristicSubscriptionFailed -= OnCharacteristicSubscriptionFailed;
            _bluetoothLE.StopScan();
            if (!string.IsNullOrEmpty(_discoveredPM5DeviceId))
            {
                _bluetoothLE.DisconnectFromDevice(_discoveredPM5DeviceId);
            }
        }
        StopDataSimulation();
        _subscriptionQueue.Clear();
        CancelInvoke(nameof(ProcessSubscriptionQueue));
    }
}
