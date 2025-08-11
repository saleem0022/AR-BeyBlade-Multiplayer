using UnityEngine;
using UnityEngine.XR.ARFoundation;
using TMPro;

public class ARDebugState : MonoBehaviour
{
    void Update()
    {
        Debug.Log($"[AR] State: {ARSession.state} | Reason: {ARSession.notTrackingReason}");
    }
}
