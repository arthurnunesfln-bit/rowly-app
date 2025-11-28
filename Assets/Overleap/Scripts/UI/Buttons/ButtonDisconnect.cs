using UnityEngine;
using UnityEngine.UI;

public class ButtonDisconnect : ButtonDevice
{
    public override void Execute()
    {
        _connector.DisconnectFromPM5();
    }

    public override void OnDeviceDiscovered()
    {
        _button.interactable = false;
    }

    public override void OnDeviceConnected()
    {
        _button.interactable = true;
    }

    public override void OnDeviceDisconnected()
    {
        _button.interactable = false;
    }
}
