using System.Collections;
using UnityEngine;

public class DopplerRadar : MonoBehaviour
{
    [Header("Radar Settings")]
    public Camera radarCamera;
    public float sweepInterval = 3.0f; // Seconds between radar updates

    void Start()
    {
        if (radarCamera != null)
        {
            // Turn off automatic real-time rendering
            radarCamera.enabled = false;

            // Start the sweeping loop
            StartCoroutine(RadarSweepRoutine());
        }
        else
        {
            Debug.LogError("Assign the Radar Camera in the Inspector!");
        }
    }

    IEnumerator RadarSweepRoutine()
    {
        while (true)
        {
            // Force the camera to take exactly one picture
            radarCamera.Render();

            // NOTE: Later, you can add code right here to play a "beep" sound effect!

            // Wait for the defined interval before sweeping again
            yield return new WaitForSeconds(sweepInterval);
        }
    }
}