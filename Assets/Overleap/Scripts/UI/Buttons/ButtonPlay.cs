using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ButtonPlay : ButtonDevice
{
    public ChallengeId challengeDistance = ChallengeId.Easy;

    protected override void OnEnable()
    {
        base.OnEnable();
        _button.interactable = true;
    }

    public override void Execute()
    {
        SceneTransitionManager.LoadScene("5.GameScene");
        GameManager.Instance.SetChallenge(challengeDistance);
    }

    public override void OnDeviceDiscovered()
    {
        //_button.interactable = false;
    }

    public override void OnDeviceConnected()
    {
        //_button.interactable = true;
    }

    public override void OnDeviceDisconnected()
    {
        //_button.interactable = false;
    }
}
