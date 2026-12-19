using System.Collections.Generic;
using UnityEngine;

public class BuildingPlacer : MonoBehaviour
{
    [SerializeField] private GridXY grid;
    [SerializeField] private Camera mainCamera;
    [SerializeField] private GameObject resourceNodePrefab;
    [SerializeField] private GameObject townPrefab;
    [SerializeField] private int footprintSize = 5;
    [SerializeField] private int startingResourceAmount = 20;

    private GridIndex spawnAreaCenter;

    private void Awake()
    {
        if (grid == null)
            grid = FindFirstObjectByType<GridXY>();

        if (mainCamera == null)
            mainCamera = Camera.main;
    }

    private void Start()
    {
        if (grid == null || mainCamera == null)
            return;

        spawnAreaCenter = grid.GetGridIndex(mainCamera.transform.position);
        SpawnRandomPrefab(resourceNodePrefab, RoadDestinationType.Resource);
        SpawnBuildingAtMouse();
    }

    private void SpawnBuildingAtMouse()
    {
        SpawnRandomPrefab(townPrefab, RoadDestinationType.Town);
    }

    private bool CanPlaceBuilding(GridIndex bottomLeftIndex, Vector2Int accessOffset)
    {
        List<GridIndex> footprint = GetFootprintIndices(bottomLeftIndex);

        foreach (GridIndex index in footprint)
        {
            Node node = grid.GetNode(index.X, index.Y);

            if (node == null || !node.IsAvailable)
            {
                return false;
            }
        }

        int accessX = bottomLeftIndex.X + accessOffset.x;
        int accessY = bottomLeftIndex.Y + accessOffset.y;
        if (IsInsideFootprint(accessOffset))
            return false;

        Node accessNode = grid.GetNode(accessX, accessY);
        return accessNode != null && accessNode.CanBeAccessPoint;
    }

    private void PlaceBuilding(Node bottomLeftNode, GameObject building, Vector2Int accessOffset)
    {
        List<GridIndex> footprint = GetFootprintIndices(bottomLeftNode.GridIndex);

        foreach (GridIndex index in footprint)
        {
            Node node = grid.GetNode(index.X, index.Y);
            if (node != null)
            {
                node.SetObject(building);
            }
        }

        building.transform.position = CalculateBuildingOrigin(bottomLeftNode.GridIndex);

        RoadDestination destination = building.GetComponent<RoadDestination>();
        if (destination == null)
        {
            destination = building.AddComponent<RoadDestination>();
            destination.SetAccessOffset(accessOffset);
        }

        destination.Initialize(grid, bottomLeftNode.GridIndex);

        DestinationInventory inventory = building.GetComponent<DestinationInventory>();
        if (inventory == null)
            inventory = building.AddComponent<DestinationInventory>();
        inventory.Initialize(destination.DestinationType, startingResourceAmount);
    }

    public bool SpawnRandomBuilding()
    {
        return SpawnRandomPrefab(townPrefab, RoadDestinationType.Town);
    }

    private bool SpawnRandomPrefab(GameObject prefab, RoadDestinationType destinationType)
    {
        if (grid == null || prefab == null || footprintSize <= 0)
            return false;

        RoadDestination prefabDestination = prefab.GetComponent<RoadDestination>();
        Vector2Int accessOffset = prefabDestination != null
            ? prefabDestination.AccessOffset
            : new Vector2Int(footprintSize / 2, -1);

        int areaRadius = 12;
        int minX = Mathf.Max(0, spawnAreaCenter.X - areaRadius);
        int minY = Mathf.Max(0, spawnAreaCenter.Y - areaRadius);
        int maxX = Mathf.Min(grid.Width - 1, spawnAreaCenter.X + areaRadius) - footprintSize + 1;
        int maxY = Mathf.Min(grid.Height - 1, spawnAreaCenter.Y + areaRadius) - footprintSize + 1;
        int positionsWide = maxX - minX + 1;
        int positionsHigh = maxY - minY + 1;
        if (positionsWide <= 0 || positionsHigh <= 0)
            return false;

        int positionCount = positionsWide * positionsHigh;
        int firstPosition = Random.Range(0, positionCount);
        for (int offset = 0; offset < positionCount; offset++)
        {
            int position = (firstPosition + offset) % positionCount;
            int x = minX + position % positionsWide;
            int y = minY + position / positionsWide;
            GridIndex bottomLeftIndex = new GridIndex(x, y, 0);
            if (!CanPlaceBuilding(bottomLeftIndex, accessOffset))
                continue;

            Node bottomLeftNode = grid.GetNode(x, y);
            GameObject instance = Instantiate(prefab, CalculateBuildingOrigin(bottomLeftIndex), Quaternion.identity);
            RoadDestination destination = instance.GetComponent<RoadDestination>();
            if (destination == null)
                destination = instance.AddComponent<RoadDestination>();
            destination.SetDestinationType(destinationType);
            PlaceBuilding(bottomLeftNode, instance, accessOffset);
            return true;
        }

        return false;
    }

    private Vector3 CalculateBuildingOrigin(GridIndex bottomLeftIndex)
    {
        Vector3 nodeCenter = grid.GetNodeCenter(bottomLeftIndex);
        float offset = (footprintSize - 1) * grid.CellSize * 0.5f;
        return nodeCenter + new Vector3(offset, offset, 0f);
    }

    private List<GridIndex> GetFootprintIndices(GridIndex bottomLeftIndex)
    {
        List<GridIndex> indices = new List<GridIndex>();

        for (int x = 0; x < footprintSize; x++)
        {
            for (int y = 0; y < footprintSize; y++)
            {
                indices.Add(new GridIndex(bottomLeftIndex.X + x, bottomLeftIndex.Y + y, 0));
            }
        }

        return indices;
    }

    private bool IsInsideFootprint(Vector2Int offset)
    {
        return offset.x >= 0 && offset.x < footprintSize && offset.y >= 0 && offset.y < footprintSize;
    }
}