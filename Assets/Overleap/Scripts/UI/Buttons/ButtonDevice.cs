using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public abstract class ButtonDevice : MonoBehaviour
{
    protected Button _button;
    protected PM5BLEConnector _connector;

    protected virtual void OnEnable()
    {
        _connector = PM5BLEConnector.Instance;
        _button = GetComponent<Button>();
        _button.onClick.AddListener(Execute);
        _button.interactable = false;

        _connector.OnDeviceDiscovered += OnDeviceDiscovered;
        _connector.OnDeviceConnected += OnDeviceConnected;
        _connector.OnDeviceDisconnected += OnDeviceDisconnected;
    }

    public abstract void Execute();

    public abstract void OnDeviceDiscovered();

    public abstract void OnDeviceConnected();

    public abstract void OnDeviceDisconnected();

    protected void OnDisable()
    {
        _button.onClick.RemoveAllListeners();
        _connector.OnDeviceDiscovered -= OnDeviceDiscovered;
        _connector.OnDeviceConnected -= OnDeviceConnected;
        _connector.OnDeviceDisconnected -= OnDeviceDisconnected;
    }
}
