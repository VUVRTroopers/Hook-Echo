using UnityEngine;

public class Supercell : MonoBehaviour
{
    [Header("Storm Dynamics")]
    public float intensity = 1f;
    public float rotation = 0f;
    public float speed = 15f;

    private Vector3 moveDirection;
    private WeatherGrid grid;
    private float eatTimer = 0f;

    [Header("Radar Echoes")]
    private Transform ffdEcho;  // Forward Flank Downdraft
    private Transform coreEcho; // Hail Core
    private Transform hookEcho; // Tornado Hook

    private Material ffdMat, coreMat, hookMat;
    private int radarLayer;

    void Awake()
    {
        // Get the Radar Layer so it only shows up on the dashboard screen
        radarLayer = LayerMask.NameToLayer("RadarEcho");
        if (radarLayer == -1) radarLayer = 0; // Fallback if layer isn't set up

        // Dynamically generate the Doppler radar anatomy!
        ffdEcho = CreateEcho("FFD", 50f, new Color(0f, 1f, 0f, 0.5f));      // Green
        coreEcho = CreateEcho("Core", 20f, new Color(1f, 0f, 0f, 0.8f));    // Red
        hookEcho = CreateEcho("Hook", 10f, new Color(0.5f, 0f, 0.5f, 1f));  // Purple
    }

    Transform CreateEcho(string echoName, float size, Color color)
    {
        // Build primitive shapes from pure code
        GameObject echo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        echo.name = echoName;
        echo.transform.SetParent(transform);
        echo.transform.localScale = new Vector3(size, 1f, size);

        // Crucial: Remove collider so the van doesn't crash into the sky
        Destroy(echo.GetComponent<Collider>());
        echo.layer = radarLayer;

        // Apply the unlit radar color
        Material mat = new Material(Shader.Find("Unlit/Color"));
        mat.color = color;
        echo.GetComponent<Renderer>().material = mat;

        // Save the materials so we can change colors dynamically later
        if (echoName == "FFD") ffdMat = mat;
        else if (echoName == "Core") coreMat = mat;
        else if (echoName == "Hook") hookMat = mat;

        return echo.transform;
    }

    public void Initialize(WeatherGrid weatherGrid, Vector3 startDir)
    {
        grid = weatherGrid;
        moveDirection = startDir;
    }

    void Update()
    {
        // 1. Move the storm
        transform.position += moveDirection * speed * Time.deltaTime;

        // 2. Consume Grid Energy rapidly
        eatTimer += Time.deltaTime;
        if (eatTimer > 0.5f)
        {
            float energyEaten = grid.ConsumeEnergy(transform.position);

            // Gain intensity if eating, lose it if starving
            intensity += (energyEaten * 0.4f) - 0.15f;

            // Rotation increases ONLY if the storm is intense AND eating huge amounts of energy
            if (intensity > 4f && energyEaten > 0.7f) rotation += 0.3f;
            else rotation -= 0.1f;

            intensity = Mathf.Clamp(intensity, 0f, 10f);
            rotation = Mathf.Clamp(rotation, 0f, 5f);

            eatTimer = 0f;
        }

        // 3. Reshape the Doppler Radar Echo dynamically!
        UpdateDopplerRadar();

        // 4. Dissipate when dead
        if (intensity <= 0) Destroy(gameObject);
    }

    void UpdateDopplerRadar()
    {
        // Scale FFD (The massive rain shield)
        float ffdSize = Mathf.Clamp(intensity * 12f, 20f, 80f);
        ffdEcho.localScale = new Vector3(ffdSize, 1f, ffdSize);
        ffdEcho.localPosition = Vector3.zero;

        // Turn FFD Yellow if the storm gets strong
        ffdMat.color = (intensity > 3f) ? Color.yellow : Color.green;

        // The Core only appears if intensity is high enough
        if (intensity > 2f)
        {
            coreEcho.gameObject.SetActive(true);
            float coreSize = Mathf.Clamp(intensity * 4f, 10f, 30f);
            coreEcho.localScale = new Vector3(coreSize, 1f, coreSize);

            // Shift core to the back-right of the storm (Classic supercell structure)
            coreEcho.localPosition = new Vector3(-ffdSize * 0.25f, 0.1f, -ffdSize * 0.25f);
        }
        else coreEcho.gameObject.SetActive(false);

        // The Hook Appendage only forms if Rotation is intense!
        if (rotation > 2.5f)
        {
            hookEcho.gameObject.SetActive(true);
            float hookSize = Mathf.Clamp(rotation * 3f, 5f, 15f);
            hookEcho.localScale = new Vector3(hookSize, 1f, hookSize);

            // Wrap the hook around the back of the core
            hookEcho.localPosition = coreEcho.localPosition + new Vector3(coreEcho.localScale.x * 0.4f, 0.2f, -coreEcho.localScale.z * 0.6f);
        }
        else hookEcho.gameObject.SetActive(false);
    }
}