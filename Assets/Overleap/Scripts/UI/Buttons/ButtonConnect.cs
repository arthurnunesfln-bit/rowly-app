using UnityEngine;
using UnityEngine.UI;

public class ButtonConnect : ButtonDevice
{
    public override void Execute()
    {
        _connector.ConnectToPM5();
    }

    public override void OnDeviceDiscovered()
    {
        _button.interactable = true;
    }

    public override void OnDeviceConnected()
    {
        _button.interactable = false;
    }

    public override void OnDeviceDisconnected()
    {
        _button.interactable = false;
    }
}
