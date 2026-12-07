using UnityEngine;

public class WeatherGrid : MonoBehaviour
{
    [Header("Grid Setup")]
    public int gridSize = 50;
    public float cellSize = 20f;
    public float simulationSpeed = 0.5f; // Makes the weather move faster

    [Header("Air Mass Winds (Fronts)")]
    public Vector2 moistAirFlow = new Vector2(0f, 0.5f);     // Warm/Moist flows North
    public Vector2 coldAirFlow = new Vector2(0.5f, -0.3f);   // Cold/Dry pushes South-East
    public float noiseScale = 0.1f;

    [Header("Weather Thresholds")]
    public float spawnInstability = 0.55f; // Threshold for a front to trigger a storm

    public GameObject supercellPrefab;

    private WeatherCell[,] cells;

    public struct WeatherCell
    {
        public float moisture;
        public float coldAir;
        public float instability;
    }

    void Start()
    {
        cells = new WeatherCell[gridSize, gridSize];
        // Tick the CA simulation much faster now (every 1 second)
        InvokeRepeating("SimulateAtmosphere", 1f, 1f);
    }

    void SimulateAtmosphere()
    {
        float time = Time.time * simulationSpeed;

        for (int x = 0; x < gridSize; x++)
        {
            for (int y = 0; y < gridSize; y++)
            {
                // Scroll the air masses to simulate frontal movement across the map
                cells[x, y].moisture = Mathf.PerlinNoise((x * noiseScale) + (time * moistAirFlow.x), (y * noiseScale) + (time * moistAirFlow.y));
                cells[x, y].coldAir = Mathf.PerlinNoise((x * noiseScale) + (time * coldAirFlow.x) + 100f, (y * noiseScale) + (time * coldAirFlow.y) + 100f);

                // A FRONT is where cold air crashes into moist air. 
                // Multiplying them simulates the exact boundary of the clash (Instability/Lift)
                cells[x, y].instability = cells[x, y].moisture * cells[x, y].coldAir;

                // INITIATION CHECK! Did the front break the cap?
                if (cells[x, y].instability > spawnInstability)
                {
                    // Check if there is already a storm nearby to prevent overlapping spam
                    if (!IsStormNearby(x, y))
                    {
                        SpawnSupercell(x, y);

                        // The storm immediately consumes the local energy
                        cells[x, y].instability = 0f;
                        cells[x, y].moisture *= 0.2f;
                    }
                }
            }
        }
    }

    bool IsStormNearby(int gx, int gy)
    {
        Supercell[] activeStorms = FindObjectsOfType<Supercell>();
        foreach (Supercell storm in activeStorms)
        {
            // Convert storm world position back to grid coordinates
            float stormGridX = (storm.transform.position.x - transform.position.x) / cellSize;
            float stormGridZ = (storm.transform.position.z - transform.position.z) / cellSize;

            // If a storm is within 8 grid cells, don't spawn another one
            if (Vector2.Distance(new Vector2(gx, gy), new Vector2(stormGridX, stormGridZ)) < 8f)
            {
                return true;
            }
        }
        return false;
    }

    void SpawnSupercell(int gridX, int gridY)
    {
        float worldX = transform.position.x + (gridX * cellSize) + (cellSize / 2f);
        float worldZ = transform.position.z + (gridY * cellSize) + (cellSize / 2f);

        Vector3 spawnPos = new Vector3(worldX, 200f, worldZ);
        GameObject storm = Instantiate(supercellPrefab, spawnPos, Quaternion.identity);

        // Storms generally ride the cold front flow (SouthEast to East)
        Vector3 stormDir = new Vector3(1f, 0f, Random.Range(-0.2f, 0.4f)).normalized;
        storm.GetComponent<Supercell>().Initialize(this, stormDir);
    }

    public float ConsumeEnergy(Vector3 worldPos)
    {
        int gx = Mathf.Clamp(Mathf.FloorToInt((worldPos.x - transform.position.x) / cellSize), 0, gridSize - 1);
        int gy = Mathf.Clamp(Mathf.FloorToInt((worldPos.z - transform.position.z) / cellSize), 0, gridSize - 1);

        float energy = cells[gx, gy].moisture + cells[gx, gy].instability;

        // The storm leaves a cold pool downdraft behind, destroying moisture
        cells[gx, gy].moisture *= 0.3f;
        cells[gx, gy].coldAir *= 0.8f;

        return energy;
    }
}