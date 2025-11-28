using System;

// Interface para abstrair o plugin Bluetooth LE.
public interface IBluetoothLEPlugin
{
    void InitializeBluetooth();
    // Inicia o escaneamento por dispositivos com os UUIDs de serviço especificados.
    void ScanForDevices(string[] serviceUUIDs);
    // Conecta a um dispositivo pelo seu ID.
    void ConnectToDevice(string deviceId);
    // Desconecta de um dispositivo pelo seu ID.
    void DisconnectFromDevice(string deviceId);
    // Inscreve-se em uma característica para receber notificações de valor.
    // onValueChange: Callback para quando o valor da característica muda.
    // isIndicate: Define se a notificação é INDICAÇÃO (confirmação) ou NOTIFICAÇÃO (sem confirmação).
    void SubscribeToCharacteristic(string deviceId, string serviceUUID, string characteristicUUID, Action<byte[]> onValueChange, bool isIndicate);
    // Para o escaneamento de dispositivos.
    void StopScan();
    // Opcional: Para escrever em uma característica (ex: para definir a taxa de amostragem).
    // void WriteCharacteristic(string deviceId, string serviceUUID, string characteristicUUID, byte[] data, bool withResponse);

    // Eventos que o plugin deve disparar.
    event Action<string, string> OnDeviceDiscovered; // deviceId, deviceName
    event Action<string> OnConnected; // deviceId
    event Action<string> OnDisconnected; // deviceId
    event Action<string, string, string, byte[]> OnCharacteristicValueChange; // deviceId, serviceUUID, characteristicUUID, data
    event Action<string, string> OnCharacteristicSubscribed; // serviceUUID, characteristicUUID
    event Action<string, string> OnCharacteristicSubscriptionFailed; // serviceUUID, characteristicUUID

    // Métodos para a simulação de dados mock (apenas para MockBluetoothLEPlugin)
    void SimulateGeneralStatusDataStep();
    void SimulateAdditionalStatus1DataStep();
    void SimulateAdditionalStatus2DataStep();
    void ResetSimulation();
}