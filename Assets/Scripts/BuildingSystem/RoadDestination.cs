using UnityEngine;

public enum RoadDestinationType
{
    Resource,
    Town,
    Factory
}

public class RoadDestination : MonoBehaviour
{
    [SerializeField] private Vector2Int accessOffset = new Vector2Int(2, -1);
    [SerializeField] private RoadDestinationType destinationType;

    private Node accessNode;

    public Vector2Int AccessOffset { get => accessOffset; }
    public RoadDestinationType DestinationType { get => destinationType; }
    public Node AccessNode { get => accessNode; }
    public GridIndex AccessGridIndex { get => accessNode != null ? accessNode.GridIndex : default; }
    public bool HasRoad { get => accessNode != null && accessNode.IsRoad; }

    public void SetAccessOffset(Vector2Int offset)
    {
        accessOffset = offset;
    }

    public void SetDestinationType(RoadDestinationType type)
    {
        destinationType = type;
    }

    public bool Initialize(GridXY grid, GridIndex footprintOrigin)
    {
        if (grid == null)
            return false;

        int accessX = footprintOrigin.X + accessOffset.x;
        int accessY = footprintOrigin.Y + accessOffset.y;
        Node resolvedAccessNode = grid.GetNode(accessX, accessY);
        if (resolvedAccessNode == null || (resolvedAccessNode.AccessDestination != null && resolvedAccessNode.AccessDestination != this))
            return false;

        if (accessNode != null && accessNode != resolvedAccessNode)
            accessNode.SetAccessDestination(null);

        accessNode = resolvedAccessNode;
        accessNode.SetAccessDestination(this, grid.CellSize);
        return true;
    }

    private void OnDestroy()
    {
        if (accessNode != null && accessNode.AccessDestination == this)
            accessNode.SetAccessDestination(null);
    }
}