using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using TMPro;
using Photon.Pun;          

public class ARPlacementAndPlaneDetectionController : MonoBehaviour
{
    ARPlaneManager m_ARPlaneManager;
    ARPlacementManager m_ARPlacementManager;

    public GameObject placeButton;
    public GameObject adjustButton;
    public GameObject searchForGameButton;
    public GameObject scaleSlider;

    public TextMeshProUGUI informUIPanel_Text;

    [Header("Wild Jump UI")]
    [Tooltip("Assign the Wild Jump Button prefab (UI) here.")]
    public GameObject wildJumpButtonPrefab;

    private GameObject wildJumpButtonInstance;
    private Coroutine waitAndSpawnRoutine;
    private Canvas cachedCanvas;

    private void Awake()
    {
        m_ARPlaneManager = GetComponent<ARPlaneManager>();
        m_ARPlacementManager = GetComponent<ARPlacementManager>();
    }

    void Start()
    {
        placeButton.SetActive(true);
        scaleSlider.SetActive(true);

        adjustButton.SetActive(false);
        searchForGameButton.SetActive(false);

        if (informUIPanel_Text)
            informUIPanel_Text.text = "Move phone to detect planes and place the Battle Arena!";
    }

    public void DisableARPlacementAndPlaneDetection()
    {
        m_ARPlaneManager.enabled = false;
        m_ARPlacementManager.enabled = false;
        SetAllPlanesActiveOrDeactive(false);

        scaleSlider.SetActive(false);

        placeButton.SetActive(false);
        adjustButton.SetActive(true);
        searchForGameButton.SetActive(true);

        // Start waiting for: joined room + local beyblade spawned
        TrySpawnWildJumpButton();

        if (informUIPanel_Text)
            informUIPanel_Text.text = "Great! You placed the ARENA..Now, search for games to BATTLE!";
    }

    public void EnableARPlacementAndPlaneDetection()
    {
        m_ARPlaneManager.enabled = true;
        m_ARPlacementManager.enabled = true;
        SetAllPlanesActiveOrDeactive(true);
        scaleSlider.SetActive(true);

        placeButton.SetActive(true);
        adjustButton.SetActive(false);
        searchForGameButton.SetActive(false);

        // Cancel any pending spawn and destroy the button
        if (waitAndSpawnRoutine != null)
        {
            StopCoroutine(waitAndSpawnRoutine);
            waitAndSpawnRoutine = null;
        }
        if (wildJumpButtonInstance != null)
        {
            Destroy(wildJumpButtonInstance);
            wildJumpButtonInstance = null;
        }

        if (informUIPanel_Text)
            informUIPanel_Text.text = "Move phone to detect planes and place the Battle Arena!";
    }

    private void SetAllPlanesActiveOrDeactive(bool value)
    {
        foreach (var plane in m_ARPlaneManager.trackables)
            plane.gameObject.SetActive(value);
    }

    // -------- Wild Jump spawn control --------

    private void TrySpawnWildJumpButton()
    {
        if (wildJumpButtonInstance != null || wildJumpButtonPrefab == null)
            return;

        if (waitAndSpawnRoutine != null)
            StopCoroutine(waitAndSpawnRoutine);

        waitAndSpawnRoutine = StartCoroutine(WaitForJoinAndBeybladeThenSpawn());
    }

    private IEnumerator WaitForJoinAndBeybladeThenSpawn()
    {
        // Wait until connected & in a room
        while (!PhotonNetwork.IsConnectedAndReady || !PhotonNetwork.InRoom)
            yield return null;

        // Wait until a local Beyblade exists (tagged "Player" and PhotonView.IsMine)
        GameObject localBey = null;
        while (localBey == null)
        {
            var candidates = GameObject.FindGameObjectsWithTag("Player");
            foreach (var go in candidates)
            {
                var view = go.GetComponent<PhotonView>();
                if (view != null && view.IsMine)
                {
                    localBey = go;
                    break;
                }
            }
            if (localBey == null) yield return null;
        }

        // 3) Instantiate the button under the first Canvas we can find
        if (cachedCanvas == null)
            cachedCanvas = FindObjectOfType<Canvas>();

        if (cachedCanvas != null && wildJumpButtonInstance == null)
            wildJumpButtonInstance = Instantiate(wildJumpButtonPrefab, cachedCanvas.transform);

        waitAndSpawnRoutine = null;
    }
}
