using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class RoadRoute
{
    public RoadDestination Start { get; }
    public RoadDestination Destination { get; }
    public IReadOnlyList<Node> Nodes { get; }

    public RoadRoute(RoadDestination start, RoadDestination destination, List<Node> nodes)
    {
        Start = start;
        Destination = destination;
        Nodes = new List<Node>(nodes);
    }
}

public sealed class DeliveryAssignment
{
    public RoadDestination Resource { get; }
    public RoadDestination Town { get; }

    public DeliveryAssignment(RoadDestination resource, RoadDestination town)
    {
        Resource = resource;
        Town = town;
    }

}

public class RoadRouteNetwork : MonoBehaviour
{
    private const int Up = 1;
    private const int Right = 2;
    private const int Down = 4;
    private const int Left = 8;

    [SerializeField] private float truckSpawnInterval = 2f;
    [SerializeField] private int truckLoadAmount = 1;
    [SerializeField] private float truckMoveSpeed = 8f;

    private GridXY grid;
    private int nextTruckId = 1;
    private readonly List<DeliveryAssignment> assignments = new List<DeliveryAssignment>();

    public IReadOnlyList<DeliveryAssignment> Assignments { get => assignments; }

    public void Initialize(GridXY roadGrid)
    {
        grid = roadGrid;
    }

    public bool TryFindRoute(RoadDestination start, RoadDestination destination, out RoadRoute route)
    {
        route = null;
        if (grid == null || start == null || destination == null || start == destination)
            return false;

        Node startNode = start.AccessNode;
        Node destinationNode = destination.AccessNode;
        if (startNode == null || destinationNode == null || !startNode.IsRoad || !destinationNode.IsRoad)
            return false;

        List<Node> openNodes = new List<Node> { startNode };
        HashSet<Node> closedNodes = new HashSet<Node>();
        Dictionary<Node, Node> previousNodes = new Dictionary<Node, Node>();
        Dictionary<Node, int> pathCosts = new Dictionary<Node, int> { [startNode] = 0 };

        while (openNodes.Count > 0)
        {
            Node currentNode = GetLowestEstimatedCostNode(openNodes, pathCosts, destinationNode);
            if (currentNode == destinationNode)
            {
                List<Node> path = ReconstructPath(previousNodes, currentNode);
                route = new RoadRoute(start, destination, path);
                return true;
            }

            openNodes.Remove(currentNode);
            closedNodes.Add(currentNode);

            foreach (Node neighbor in GetRoadNeighbors(currentNode))
            {
                if (closedNodes.Contains(neighbor))
                    continue;

                int newPathCost = pathCosts[currentNode] + 1;
                if (pathCosts.TryGetValue(neighbor, out int knownCost) && newPathCost >= knownCost)
                    continue;

                previousNodes[neighbor] = currentNode;
                pathCosts[neighbor] = newPathCost;
                if (!openNodes.Contains(neighbor))
                    openNodes.Add(neighbor);
            }
        }

        return false;
    }

    public bool TryCreateDelivery(RoadDestination resource, RoadDestination town, out RoadRoute route)
    {
        route = null;
        if (resource == null || town == null || resource.DestinationType != RoadDestinationType.Resource || town.DestinationType != RoadDestinationType.Town)
            return false;

        if (!TryFindRoute(resource, town, out route))
            return false;

        DestinationInventory resourceInventory = resource.GetComponent<DestinationInventory>();
        DestinationInventory townInventory = town.GetComponent<DestinationInventory>();
        if (resourceInventory == null || townInventory == null)
            return false;

        foreach (DeliveryAssignment assignment in assignments)
        {
            if (assignment.Resource == resource && assignment.Town == town)
                return true;
        }

        DeliveryAssignment newAssignment = new DeliveryAssignment(resource, town);
        assignments.Add(newAssignment);
        StartCoroutine(SpawnTrucks(newAssignment));

        Debug.Log($"Delivery assigned: {resource.name} -> {town.name}.", this);
        return true;
    }

    private IEnumerator SpawnTrucks(DeliveryAssignment assignment)
    {
        float spawnInterval = Mathf.Max(0.1f, truckSpawnInterval);
        Debug.Log($"Truck spawner started for {assignment.Resource.name} -> {assignment.Town.name}; interval {spawnInterval:0.##}s.", this);

        while (true)
        {
            if (assignment.Resource == null || assignment.Town == null)
            {
                Debug.Log("Truck spawner stopped because a destination was removed.", this);
                yield break;
            }

            DestinationInventory resourceInventory = assignment.Resource.GetComponent<DestinationInventory>();
            DestinationInventory townInventory = assignment.Town.GetComponent<DestinationInventory>();

            if (resourceInventory == null || townInventory == null)
                yield break;

            if (resourceInventory.ResourceAmount < truckLoadAmount)
            {
                Debug.Log($"Truck spawner stopped: {assignment.Resource.name} has no more resource for {assignment.Town.name}.", this);
                yield break;
            }

            if (TryFindRoute(assignment.Resource, assignment.Town, out RoadRoute route))
            {
                int truckId = nextTruckId++;
                GameObject truckObject = new GameObject($"Truck {truckId}: {assignment.Resource.name} to {assignment.Town.name}");
                TruckController truck = truckObject.AddComponent<TruckController>();
                if (!truck.Initialize(route, resourceInventory, townInventory, grid.CellSize, truckLoadAmount, truckMoveSpeed))
                {
                    Destroy(truckObject);
                }
                else
                {
                    Debug.Log($"Spawned truck {truckId} on {assignment.Resource.name} -> {assignment.Town.name} ({route.Nodes.Count} road cells).", this);
                }
            }
            else
            {
                Debug.LogWarning($"Truck spawner waiting: no road path from {assignment.Resource.name} to {assignment.Town.name}.", this);
            }

            yield return new WaitForSecondsRealtime(spawnInterval);
        }
    }

    private Node GetLowestEstimatedCostNode(List<Node> openNodes, Dictionary<Node, int> pathCosts, Node destinationNode)
    {
        Node lowestNode = openNodes[0];
        int lowestEstimatedCost = pathCosts[lowestNode] + GetManhattanDistance(lowestNode, destinationNode);

        for (int i = 1; i < openNodes.Count; i++)
        {
            Node candidate = openNodes[i];
            int estimatedCost = pathCosts[candidate] + GetManhattanDistance(candidate, destinationNode);
            if (estimatedCost < lowestEstimatedCost)
            {
                lowestNode = candidate;
                lowestEstimatedCost = estimatedCost;
            }
        }

        return lowestNode;
    }

    private int GetManhattanDistance(Node first, Node second)
    {
        return Mathf.Abs(first.GridIndex.X - second.GridIndex.X) + Mathf.Abs(first.GridIndex.Y - second.GridIndex.Y);
    }

    private List<Node> ReconstructPath(Dictionary<Node, Node> previousNodes, Node destinationNode)
    {
        List<Node> path = new List<Node> { destinationNode };
        Node currentNode = destinationNode;

        while (previousNodes.TryGetValue(currentNode, out Node previousNode))
        {
            path.Add(previousNode);
            currentNode = previousNode;
        }

        path.Reverse();
        return path;
    }

    private List<Node> GetRoadNeighbors(Node node)
    {
        List<Node> neighbors = new List<Node>(4);
        int x = node.GridIndex.X;
        int y = node.GridIndex.Y;
        int mask = node.RoadMask;

        AddRoadNeighbor(neighbors, x, y + 1, (mask & Up) != 0);
        AddRoadNeighbor(neighbors, x + 1, y, (mask & Right) != 0);
        AddRoadNeighbor(neighbors, x, y - 1, (mask & Down) != 0);
        AddRoadNeighbor(neighbors, x - 1, y, (mask & Left) != 0);
        return neighbors;
    }

    private void AddRoadNeighbor(List<Node> neighbors, int x, int y, bool connected)
    {
        if (!connected)
            return;

        Node neighbor = grid.GetNode(x, y);
        if (neighbor != null && neighbor.IsRoad)
            neighbors.Add(neighbor);
    }
}   