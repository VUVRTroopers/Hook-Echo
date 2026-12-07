using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float smoothSpeed = 5f;

    // The fixed distance away from the van
    public Vector3 offset = new Vector3(-30f, 45f, -30f);

    // The fixed true isometric angle (Pitch, Yaw, Roll)
    public Vector3 isometricRotation = new Vector3(35f, 45f, 0f);

    void LateUpdate()
    {
        if (target == null) return;

        // 1. Calculate where the camera wants to be based on the offset
        Vector3 targetPosition = target.position + offset;

        // 2. ANTI-CLIPPING TERRAIN PROTECTION
        // This ensures the camera never gets swallowed by a neighboring procedural hill
        if (Terrain.activeTerrain != null)
        {
            // Calculate the exact world height of the dirt directly under the camera's intended spot
            float terrainHeightAtCamera = Terrain.activeTerrain.SampleHeight(targetPosition)
                                          + Terrain.activeTerrain.transform.position.y;

            // If the camera is about to dip below the dirt, push it up so it skims the surface!
            if (targetPosition.y < terrainHeightAtCamera + 5f)
            {
                targetPosition.y = terrainHeightAtCamera + 5f;
            }
        }

        // 3. Smoothly glide to that protected position (The bouncy feel!)
        transform.position = Vector3.Lerp(transform.position, targetPosition, smoothSpeed * Time.deltaTime);

        // 4. Lock the rotation to a true isometric angle.
        // This removes the "awkward tilting" caused by LookAt and feels highly polished.
        transform.rotation = Quaternion.Euler(isometricRotation);
    }
}