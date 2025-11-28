using System;
using UnityEngine;

public class ShatalmicBLEPlugin : IBluetoothLEPlugin
{
    public event Action<string, string> OnDeviceDiscovered;
    public event Action<string> OnConnected;
    public event Action<string> OnDisconnected;
    public event Action<string, string, string, byte[]> OnCharacteristicValueChange;
    public event Action<string, string> OnCharacteristicSubscribed;
    public event Action<string, string> OnCharacteristicSubscriptionFailed;

    [Header("Configuração do PM5")]
    public string deviceName = "PM5"; // The BLE name can be "PM5", "Concept2 PM5, etc...
    public string serviceUUID = "CE060030-43E5-11E4-916C-0800200C9A66"; // Example: Rowing General Data
    public string characteristicUUID = "CE060031-43E5-11E4-916C-0800200C9A66";

    private string connectedID;

    public void ConnectToDevice(string deviceId)
    {
        BluetoothLEHardwareInterface.ConnectToPeripheral(deviceId, null, null,
        (connectedAddress, service, characteristic) =>
        {
            connectedID = connectedAddress;
            OnConnected?.Invoke(deviceId);
            Debug.Log($"Real conectado a: {connectedID}");
        });
    }

    public void DisconnectFromDevice(string deviceId)
    {
        Debug.Log($"Real DisconnectFromDevice: {deviceId}");
        if (connectedID == deviceId)
        {
            connectedID = null;
            BluetoothLEHardwareInterface.DisconnectPeripheral(connectedID, (addr) =>
            {
                connectedID = null;
                OnDisconnected?.Invoke(deviceId);
                Debug.Log($"Desconectado de: {deviceId}");
            });
        }
    }

    public void InitializeBluetooth()
    {
        BluetoothLEHardwareInterface.Initialize(true, false, () => {
            Debug.Log("Bluetooth inicializado com sucesso");
        }, (error) => {
            Debug.Log($"Erro ao inicializar Bluetooth: {error}");
        });
    }

    public void ResetSimulation()
    {
        Debug.Log("Reinicia Simulação");
    }

    public void ScanForDevices(string[] serviceUUIDs)
    {
        Debug.Log("Escaneando por dispositivos...");

        BluetoothLEHardwareInterface.ScanForPeripheralsWithServices(null,
        (address, name) =>
        {
            Debug.Log($"Dispositivo encontrado: [{name}]" + " -> " + address);
            if (!string.IsNullOrEmpty(name) && name.Contains(deviceName))
            {
                OnDeviceDiscovered?.Invoke(address, name);
                Debug.Log("PM5 encontrado! Conectando...");
            }
        },
        null);
    }

    public void SimulateAdditionalStatus1DataStep()
    {
        throw new NotImplementedException();
    }

    public void SimulateAdditionalStatus2DataStep()
    {
        throw new NotImplementedException();
    }

    public void SimulateGeneralStatusDataStep()
    {
        throw new NotImplementedException();
    }

    public void StopScan()
    {
        BluetoothLEHardwareInterface.StopScan();
    }

    public void SubscribeToCharacteristic(string deviceId, string serviceUUID, string characteristicUUID, Action<byte[]> onValueChange, bool isIndicate)
    {
        BluetoothLEHardwareInterface.SubscribeCharacteristicWithDeviceAddress(
            connectedID,
            serviceUUID,
            characteristicUUID,
            (notifyAddress, notifyCharacteristic) =>
            {
                OnCharacteristicSubscribed?.Invoke(serviceUUID, characteristicUUID);
            },
            (deviceAddr, charUUID, bytes) =>
            {
                OnCharacteristicValueChange?.Invoke(deviceId, serviceUUID, characteristicUUID, bytes);
            }
        );
    }
}