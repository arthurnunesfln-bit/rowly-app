using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class VersionHelper : MonoBehaviour {

    [SerializeField] private string prefix;
    [SerializeField] private string suffix;

    void Start() {
        //Ouput the current Application version into the Text object.
        GetComponent<TextMeshProUGUI>().text = $"{prefix}{Application.version}{suffix}";
    }

}
