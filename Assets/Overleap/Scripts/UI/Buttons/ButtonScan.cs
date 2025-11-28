using UnityEngine;
using UnityEngine.UI;

public class ButtonScan : ButtonDevice
{
    protected override void OnEnable()
    {
        base.OnEnable();
        _button.interactable = true;
    }

    public override void Execute()
    {
        _connector.StartScan();
    }

    public override void OnDeviceDiscovered()
    {
        _button.interactable = false;
    }

    public override void OnDeviceConnected()
    {
        _button.interactable = false;
    }

    public override void OnDeviceDisconnected()
    {
        _button.interactable = true;
    }
}
