using UnityEngine;
using Photon.Pun; // Remove if not using multiplayer

public class WildJumpManager : MonoBehaviour
{
    [Header("Wild Jump Settings")]
    public float jumpForce = 0.1f;
    public float cooldown = 3f;


    private float lastJumpTime = -10f;
    private Rigidbody rb;
    private PhotonView pv;
    private Spinner spinnerScript;



    void Start()
    {
        // Try to auto-find the local player's Beyblade in multiplayer
        FindLocalBeyblade();
    }

    // Finds the local player's Beyblade automatically
    public void FindLocalBeyblade()
    {
        GameObject[] allBeyblades = GameObject.FindGameObjectsWithTag("Player");
        foreach (GameObject bey in allBeyblades)
        {
            PhotonView view = bey.GetComponent<PhotonView>();
            if (view != null && view.IsMine) // Local player’s Beyblade
            {
                rb = bey.GetComponent<Rigidbody>();
                pv = view;
                spinnerScript = bey.GetComponent<Spinner>();
                Debug.Log("WildJumpManager linked to: " + bey.name);
                return;
            }
        }


        Debug.LogWarning("No local Beyblade found yet!");
    }

    // Called by UI Button
    public void PerformJump()
    {
        if (rb == null) return;

        // Multiplayer check
        if (pv != null && !pv.IsMine) return;

        if (Time.time - lastJumpTime < cooldown) return;
        lastJumpTime = Time.time;

        // Reset vertical velocity for consistent jump
        Vector3 vel = rb.velocity;
        vel.y = 0f;
        rb.velocity = vel;

        // Apply upward force
        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);

        // Optional spin boost
        if (spinnerScript != null)
            spinnerScript.spinSpeed *= 1.05f;

        Debug.Log("Wild Jump!");
    }
}
