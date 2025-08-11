using UnityEngine;
using UnityEngine.Android;
using UnityEngine.XR.ARFoundation;
using System.Collections;

public class ARPermissionStarter : MonoBehaviour
{
    public ARSession arSession; // Drag your AR Session here in Inspector

    IEnumerator Start()
    {
#if UNITY_ANDROID
        if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
        {
            Permission.RequestUserPermission(Permission.Camera);
            // Wait until permission dialog is resolved
            while (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                yield return null;
            }
        }
#endif
        // Once permission is granted, enable AR Session
        if (arSession != null)
            arSession.enabled = true;
    }
}
