using UnityEngine;

public class TerrainGenerator : MonoBehaviour
{
    private Terrain terrain;

    [Header("Hill Dimensions")]
    public float depth = 5f;  // Reduced from 15f for much flatter terrain
    public float scale = 8f;  // Reduced from 20f for wider, more gradual slopes

    [Header("Seed Settings")]
    public bool randomizeSeed = true;
    private float offsetX;
    private float offsetY;

    [Header("Player Settings")]
    public Transform playerVan;

    void Start()
    {
        terrain = GetComponent<Terrain>();

        if (randomizeSeed)
        {
            offsetX = Random.Range(0f, 9999f);
            offsetY = Random.Range(0f, 9999f);
        }

        // 1. GENERATE THE HILLS
        terrain.terrainData = GenerateTerrain(terrain.terrainData);

        // 2. FORCE PHYSICS TO MATCH
        TerrainCollider col = GetComponent<TerrainCollider>();
        if (col != null) col.terrainData = terrain.terrainData;

        // 3. SNAP VAN TO SURFACE
        if (playerVan != null)
        {
            // Calculate height and teleport safely on top of the newly generated terrain
            float groundHeight = terrain.SampleHeight(playerVan.position);
            playerVan.position = new Vector3(playerVan.position.x, groundHeight + 2f, playerVan.position.z);
        }
    }

    TerrainData GenerateTerrain(TerrainData terrainData)
    {
        terrainData.heightmapResolution = 513;
        terrainData.size = new Vector3(terrainData.size.x, depth, terrainData.size.z);
        terrainData.SetHeights(0, 0, CalculateHeights());
        return terrainData;
    }

    float[,] CalculateHeights()
    {
        int width = terrain.terrainData.heightmapResolution;
        int height = terrain.terrainData.heightmapResolution;
        float[,] heights = new float[width, height];

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                float xCoord = (float)x / width * scale + offsetX;
                float yCoord = (float)y / height * scale + offsetY;
                heights[x, y] = Mathf.PerlinNoise(xCoord, yCoord);
            }
        }
        return heights;
    }
}