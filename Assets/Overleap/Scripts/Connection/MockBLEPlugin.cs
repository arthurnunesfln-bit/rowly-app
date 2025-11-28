using UnityEngine;
using System;
using System.Collections.Generic;

// Implementação de "mock" (simulada) do plugin Bluetooth LE para fins de demonstração.
public class MockBLEPlugin : IBluetoothLEPlugin
{
    public event Action<string, string> OnDeviceDiscovered;
    public event Action<string> OnConnected;
    public event Action<string> OnDisconnected;
    public event Action<string, string, string, byte[]> OnCharacteristicValueChange;
    public event Action<string, string> OnCharacteristicSubscribed;
    public event Action<string, string> OnCharacteristicSubscriptionFailed;

    private Dictionary<string, string> discoveredDevices = new Dictionary<string, string>(); // deviceId -> deviceName
    private string connectedDeviceId;

    // UUIDs para a simulação de dados mock
    private const string C2_BASE_UUID = "CE06XXXX-43E5-11E4-916C-0800200C9A66";
    private const string C2_ROWING_SERVICE_UUID_SUFFIX = "0030";
    private const string C2_GENERAL_STATUS_CHAR_UUID_SUFFIX = "0031";
    private const string C2_ADDITIONAL_STATUS1_CHAR_UUID_SUFFIX = "0032";
    private const string C2_ADDITIONAL_STATUS2_CHAR_UUID_SUFFIX = "0033";

    private string _pm5ServiceUUID;
    private string _generalStatusCharUUID;
    private string _additionalStatus1CharUUID;
    private string _additionalStatus2CharUUID;

    private float mockElapsedTime = 0.0f;
    private float mockDistance = 0.0f;
    private int mockStrokeRate = 25;
    private int mockHeartrate = 70;
    private float mockCurrentPace = 100.0f; // in seconds
    private float mockAveragePace = 100.0f; // in seconds
    private int mockAveragePower = 150;
    private int mockTotalCalories = 0;

    public static float MOCK_DATA_UPDATE_RATE = 0.25f; // 250ms

    public MockBLEPlugin()
    {
        // Constrói os UUIDs completos substituindo 'XXXX'
        _pm5ServiceUUID = C2_BASE_UUID.Replace("XXXX", C2_ROWING_SERVICE_UUID_SUFFIX);
        _generalStatusCharUUID = C2_BASE_UUID.Replace("XXXX", C2_GENERAL_STATUS_CHAR_UUID_SUFFIX);
        _additionalStatus1CharUUID = C2_BASE_UUID.Replace("XXXX", C2_ADDITIONAL_STATUS1_CHAR_UUID_SUFFIX);
        _additionalStatus2CharUUID = C2_BASE_UUID.Replace("XXXX", C2_ADDITIONAL_STATUS2_CHAR_UUID_SUFFIX);
    }

    public void InitializeBluetooth()
    {
        Debug.Log("Mock Bluetooth inicializado.");
    }

    public void ScanForDevices(string[] serviceUUIDs)
    {
        Debug.Log("Mock ScanForDevices iniciado.");
        string mockDeviceId = "PM5_Mock_Device_ID_123";
        string mockDeviceName = "Concept2 PM5 123456789";
        if (!discoveredDevices.ContainsKey(mockDeviceId))
        {
            discoveredDevices.Add(mockDeviceId, mockDeviceName);
            //UnityMainThreadDispatcher.Instance().Enqueue(() =>
            //{
                OnDeviceDiscovered?.Invoke(mockDeviceId, mockDeviceName);
                Debug.Log($"Dispositivo Mock Descoberto: {mockDeviceName} ({mockDeviceId})");
            //});
        }
    }

    public void ConnectToDevice(string deviceId)
    {
        Debug.Log($"Mock ConnectToDevice: {deviceId}");
        if (discoveredDevices.ContainsKey(deviceId))
        {
            connectedDeviceId = deviceId;
            //UnityMainThreadDispatcher.Instance().Enqueue(() =>
            //{
                OnConnected?.Invoke(deviceId);
                Debug.Log($"Mock Conectado a: {discoveredDevices[deviceId]}");
            //});
        }
        else
        {
            Debug.LogWarning($"Mock Dispositivo não encontrado: {deviceId}");
        }
    }

    public void DisconnectFromDevice(string deviceId)
    {
        Debug.Log($"Mock DisconnectFromDevice: {deviceId}");
        if (connectedDeviceId == deviceId)
        {
            connectedDeviceId = null;
            //UnityMainThreadDispatcher.Instance().Enqueue(() =>
            //{
                OnDisconnected?.Invoke(deviceId);
                Debug.Log($"Mock Desconectado de: {deviceId}");
            //});
        }
    }

    public void SubscribeToCharacteristic(string deviceId, string serviceUUID, string characteristicUUID, Action<byte[]> onValueChange, bool isIndicate)
    {
        Debug.Log($"Mock SubscribeToCharacteristic: Dispositivo {deviceId}, Serviço {serviceUUID}, Característica {characteristicUUID}");
        if (connectedDeviceId == deviceId)
        {
            //UnityMainThreadDispatcher.Instance().Enqueue(() =>
            //{
                OnCharacteristicSubscribed?.Invoke(serviceUUID, characteristicUUID);
                Debug.Log($"Mock Inscrito em: {characteristicUUID}");
            //});
        }
        else
        {
            //UnityMainThreadDispatcher.Instance().Enqueue(() =>
            //{
                OnCharacteristicSubscriptionFailed?.Invoke(serviceUUID, characteristicUUID);
                Debug.LogError($"Mock Falha na inscrição: Não conectado ao dispositivo {deviceId}");
            //});
        }
    }

    public void StopScan()
    {
        // Não há invokes para cancelar aqui, pois a simulação é controlada pelo MonoBehaviour.
        Debug.Log("Mock StopScan chamado.");
    }

    // Opcional: Para escrever em uma característica (ex: para definir a taxa de amostragem).
    // public void WriteCharacteristic(string deviceId, string serviceUUID, string characteristicUUID, byte[] data, bool withResponse)
    // {
    //     Debug.Log($"Mock WriteCharacteristic: Dispositivo {deviceId}, Serviço {serviceUUID}, Característica {characteristicUUID}, Data: {BitConverter.ToString(data)}");
    // }

    // --- Métodos de Simulação de Dados ---
    public void SimulateGeneralStatusDataStep()
    {
        if (connectedDeviceId == null) return;
        mockElapsedTime += 0.25f; // Incrementa em 0.25 segundos (taxa de atualização)
        mockDistance += 0.1f; // Simula um pouco de distância

        byte[] data = new byte[19]; // Tamanho da característica 0x0031
        // Elapsed Time (0.01 sec lsb)
        int elapsedTimeRaw = Mathf.RoundToInt(mockElapsedTime * 100);
        data[0] = (byte)(elapsedTimeRaw & 0xFF);
        data[1] = (byte)((elapsedTimeRaw >> 8) & 0xFF);
        data[2] = (byte)((elapsedTimeRaw >> 16) & 0xFF);

        // Distance (0.1 m lsb)
        int distanceRaw = Mathf.RoundToInt(mockDistance * 100);
        data[3] = (byte)(distanceRaw & 0xFF);
        data[4] = (byte)((distanceRaw >> 8) & 0xFF);
        data[5] = (byte)((distanceRaw >> 16) & 0xFF);

        OnCharacteristicValueChange?.Invoke(connectedDeviceId, _pm5ServiceUUID, _generalStatusCharUUID, data);
    }

    public void SimulateAdditionalStatus1DataStep()
    {
        if (connectedDeviceId == null) return;
        // Simula pequenas variações
        mockStrokeRate = UnityEngine.Random.Range(20, 30);
        mockHeartrate = UnityEngine.Random.Range(60, 90);
        mockCurrentPace = UnityEngine.Random.Range(90.0f, 110.0f);
        mockAveragePace = (mockAveragePace * 0.9f) + (mockCurrentPace * 0.1f); // Suaviza a média

        byte[] data = new byte[17]; // Tamanho da característica 0x0032
        // Preenche com dados mock para Stroke Rate, Heartrate, Current Pace, Average Pace
        data[5] = (byte)mockStrokeRate;
        data[6] = (byte)mockHeartrate;

        int currentPaceRaw = Mathf.RoundToInt(mockCurrentPace * 100);
        data[7] = (byte)(currentPaceRaw & 0xFF);
        data[8] = (byte)((currentPaceRaw >> 8) & 0xFF);

        int averagePaceRaw = Mathf.RoundToInt(mockAveragePace * 100);
        data[9] = (byte)(averagePaceRaw & 0xFF);
        data[10] = (byte)((averagePaceRaw >> 8) & 0xFF);

        OnCharacteristicValueChange?.Invoke(connectedDeviceId, _pm5ServiceUUID, _additionalStatus1CharUUID, data);
    }

    public void SimulateAdditionalStatus2DataStep()
    {
        if (connectedDeviceId == null) return;
        mockAveragePower = UnityEngine.Random.Range(100, 200);
        mockTotalCalories += UnityEngine.Random.Range(0, 2); // Incrementa calorias

        byte[] data = new byte[20]; // Tamanho da característica 0x0033
        // Preenche com dados mock para Average Power, Total Calories
        data[5] = (byte)(mockAveragePower & 0xFF);
        data[6] = (byte)((mockAveragePower >> 8) & 0xFF);

        data[7] = (byte)(mockTotalCalories & 0xFF);
        data[8] = (byte)((mockTotalCalories >> 8) & 0xFF);

        OnCharacteristicValueChange?.Invoke(connectedDeviceId, _pm5ServiceUUID, _additionalStatus2CharUUID, data);
    }

    public void ResetSimulation()
    {
        mockElapsedTime = 0.0f;
        mockDistance = 0.0f;
        mockStrokeRate = 25;
        mockHeartrate = 70;
        mockCurrentPace = 100.0f;
        mockAveragePace = 100.0f;
        mockAveragePower = 150;
        mockTotalCalories = 0;
        Debug.Log("Mock Simulation Reset.");
    }
}