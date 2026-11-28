using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections;

public class WaveFunctionCollapse : MonoBehaviour
{
    public Tilemap tilemap;
    public WFCTile[] tiles;

    public int width = 40;
    public int height = 20;

    // Each cell stores its remaining possible tiles
    private List<WFCTile>[,] grid;

    [Min(0f)]
    public float collapseDelay = 0.02f;

    private Coroutine generationCoroutine;

    // Direction indices correspond to WFCTile.IsCompatible()
    private readonly Vector2Int[] directions =
    {
        Vector2Int.up,
        Vector2Int.right,
        Vector2Int.down,
        Vector2Int.left
    };

    void Start()
    {
        Generate();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            Generate();
        }
    }

    public void Generate()
    {
        // Stop any ongoing generation before starting a new one
        if (generationCoroutine != null)
        {
            StopCoroutine(generationCoroutine);
        }

        generationCoroutine = StartCoroutine(GenerateRoutine());
    }

    void InitializeGrid()
    {
        grid = new List<WFCTile>[width, height];

        // Initialize every cell with all possible tiles
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                grid[x, y] = new List<WFCTile>(tiles);
            }
        }
    }

    IEnumerator GenerateRoutine()
    {
        // Retry generation up to 20 times in case of contradictions
        for (int attempt = 0; attempt < 20; attempt++)
        {
            tilemap.ClearAllTiles();
            InitializeGrid();

            while (true)
            {
                Vector2Int? position = FindLowestEntropy();

                // Finish when all cells are collapsed
                if (position == null)
                {
                    DrawCollapsedTiles();
                    generationCoroutine = null;
                    yield break;
                }

                Vector2Int pos = position.Value;

                WFCTile selected = SelectWeightedTile(
                    grid[pos.x, pos.y]
                );

                // Collapse the selected cell to a single tile
                grid[pos.x, pos.y] = new List<WFCTile>
                {
                    selected
                };

                // Propagate constraints and restart if a contradiction occurs
                if (!Propagate(pos))
                {
                    break;
                }

                DrawCollapsedTiles();

                // Delay between collapse iterations for visualization
                yield return new WaitForSeconds(collapseDelay);
            }

            Debug.Log("Contradiction");
            yield return null;
        }

        Debug.LogWarning("Failed to generate map");
        generationCoroutine = null;
    }

    // Render newly collapsed cells
    void DrawCollapsedTiles()
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Vector3Int position = new Vector3Int(x, y, 0);

                if (grid[x, y].Count == 1 &&
                    !tilemap.HasTile(position))
                {
                    tilemap.SetTile(
                        position,
                        grid[x, y][0].tile
                    );
                }
            }
        }
    }

    // Find an uncollapsed cell with the fewest possibilities
    Vector2Int? FindLowestEntropy()
    {
        int minimum = int.MaxValue;

        List<Vector2Int> candidates =
            new List<Vector2Int>();

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                int entropy = grid[x, y].Count;

                if (entropy <= 1)
                    continue;

                // Discard previous candidates if a lower entropy is found
                if (entropy < minimum)
                {
                    minimum = entropy;
                    candidates.Clear();
                }

                if (entropy == minimum)
                {
                    candidates.Add(new Vector2Int(x, y));
                }
            }
        }

        if (candidates.Count == 0)
            return null;

        // Randomly choose between cells with equal minimum entropy
        return candidates[Random.Range(0, candidates.Count)];
    }

    // Select a random tile based on its weight
    WFCTile SelectWeightedTile(List<WFCTile> options)
    {
        float totalWeight = 0;

        foreach (WFCTile tile in options)
            totalWeight += tile.weight;

        float random = Random.Range(0f, totalWeight);

        foreach (WFCTile tile in options)
        {
            random -= tile.weight;

            if (random <= 0)
                return tile;
        }

        return options[options.Count - 1];
    }

    // Propagate constraints throughout neighboring cells
    bool Propagate(Vector2Int start)
    {
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        queue.Enqueue(start);

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();

            // Check all four neighboring cells
            for (int d = 0; d < 4; d++)
            {
                Vector2Int neighbor = current + directions[d];

                if (!IsInsideGrid(neighbor))
                    continue;

                List<WFCTile> currentOptions =
                    grid[current.x, current.y];

                List<WFCTile> neighborOptions =
                    grid[neighbor.x, neighbor.y];

                int previousCount = neighborOptions.Count;

                // Iterate backwards to safely remove incompatible tiles
                for (int i = neighborOptions.Count - 1; i >= 0; i--)
                {
                    WFCTile neighborTile = neighborOptions[i];

                    bool compatible = false;

                    // The neighbor tile must match at least one current option
                    foreach (WFCTile currentTile in currentOptions)
                    {
                        if (currentTile.IsCompatible(neighborTile, d))
                        {
                            compatible = true;
                            break;
                        }
                    }

                    if (!compatible)
                    {
                        neighborOptions.RemoveAt(i);
                    }
                }

                // Contradiction: no valid possibilities remain
                if (neighborOptions.Count == 0)
                    return false;

                // Continue propagation if the neighbor's possibilities changed
                if (neighborOptions.Count < previousCount)
                    queue.Enqueue(neighbor);
            }
        }

        return true;
    }

    // Check whether the position is within the grid boundaries
    bool IsInsideGrid(Vector2Int position)
    {
        return position.x >= 0 &&
               position.x < width &&
               position.y >= 0 &&
               position.y < height;
    }
}