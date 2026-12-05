using UnityEngine;

public class RedLightStudioSwitch : MonoBehaviour, IInteractable
{
    [Header("2004 Studio Lights")]
    public Light redStudioLight;
    public Light normalRoomLight;

    [Header("Hidden Coded Numbers (04_02)")]
    [Tooltip("Objects revealed ONLY while the red light is switched on (e.g. Clue_CodedNumbers).")]
    public GameObject[] redLightHiddenObjects;

    private bool isRedLightOn = false;

    void Start()
    {
        // Restore red-light state if player already switched it on earlier
        bool alreadyRevealed = CaseManager.Instance != null && CaseManager.Instance.HasFlag("red_light_revealed");
        SetRedLightState(alreadyRevealed, notify: false);
    }

    public string GetInteractPrompt()
    {
        return isRedLightOn ? "Turn Off Red Studio Light" : "Turn On Red Studio Light";
    }

    public void Interact(PlayerInteractor interactor)
    {
        SetRedLightState(!isRedLightOn, notify: true);
    }

    void SetRedLightState(bool turnOn, bool notify)
    {
        isRedLightOn = turnOn;

        if (redStudioLight != null)
            redStudioLight.enabled = turnOn;

        if (normalRoomLight != null)
            normalRoomLight.enabled = !turnOn;

        if (redLightHiddenObjects != null)
        {
            foreach (GameObject obj in redLightHiddenObjects)
                if (obj != null) obj.SetActive(turnOn);
        }

        if (turnOn && CaseManager.Instance != null)
        {
            bool firstTime = !CaseManager.Instance.HasFlag("red_light_revealed");
            CaseManager.Instance.SetFlag("red_light_revealed");

            if (notify && firstTime)
                CaseManager.Instance.QueueNotification("RED LIGHT ON: Hidden numbers appeared on the studio paintings!");
        }
    }
}