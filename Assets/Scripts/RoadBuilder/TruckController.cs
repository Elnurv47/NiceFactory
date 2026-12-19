using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TruckController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 8f;

    private static Sprite truckSprite;
    private RoadDestination resource;
    private RoadDestination town;
    private DestinationInventory townInventory;
    private float cellSize;
    private int cargo;

    public int Cargo { get => cargo; }

    public bool Initialize(
        RoadRoute route,
        DestinationInventory sourceInventory,
        DestinationInventory destinationInventory,
        float gridCellSize,
        int resourceAmount,
        float truckSpeed)
    {
        if (route == null || route.Start == null || route.Destination == null || sourceInventory == null || destinationInventory == null)
            return false;

        if (!sourceInventory.TryTakeResource(resourceAmount))
            return false;

        resource = route.Start;
        town = route.Destination;
        townInventory = destinationInventory;
        cellSize = gridCellSize;
        moveSpeed = truckSpeed;
        cargo = resourceAmount;

        if (resource.AccessNode != null)
        {
            Vector3 startPosition = resource.AccessNode.transform.position;
            startPosition.z -= 0.5f;
            transform.position = startPosition;
        }

        CreateVisual();
        Debug.Log($"{name} loaded {cargo} resource at {resource.name}.", this);
        StartCoroutine(Deliver(route));
        return true;
    }

    private IEnumerator Deliver(RoadRoute route)
    {
        if (route == null)
        {
            DestroyTruck();
            yield break;
        }

        yield return FollowRoute(route.Nodes);

        if (town != null && townInventory != null && townInventory.ReceiveResource(cargo))
        {
            Debug.Log($"{name} delivered {cargo} resource to {town.name}. Town total: {townInventory.ResourceAmount}.", this);
        }

        cargo = 0;
        DestroyTruck();
    }

    private void DestroyTruck()
    {
        Destroy(gameObject);
    }

    private IEnumerator FollowRoute(IReadOnlyList<Node> nodes)
    {
        for (int i = 1; i < nodes.Count; i++)
        {
            Node targetNode = nodes[i];
            if (targetNode == null)
                yield break;

            Vector3 targetPosition = targetNode.transform.position;
            targetPosition.z = transform.position.z;
            while ((transform.position - targetPosition).sqrMagnitude > 0.0001f)
            {
                transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);
                yield return null;
            }
        }
    }

    private void CreateVisual()
    {
        float size = cellSize > 0f ? cellSize : 1f;
        CreatePart("TruckBody", new Vector3(-size * 0.04f, size * 0.08f, 0f), new Vector3(size * 0.62f, size * 0.34f, 1f), new Color(0.94f, 0.58f, 0.16f, 1f), 30);
        CreatePart("TruckCab", new Vector3(size * 0.25f, -size * 0.03f, -0.01f), new Vector3(size * 0.24f, size * 0.28f, 1f), new Color(0.97f, 0.84f, 0.48f, 1f), 31);
    }

    private void CreatePart(string partName, Vector3 localPosition, Vector3 localScale, Color color, int sortingOrder)
    {
        GameObject part = new GameObject(partName);
        part.transform.SetParent(transform, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = localScale;

        SpriteRenderer renderer = part.AddComponent<SpriteRenderer>();
        renderer.sprite = GetTruckSprite();
        renderer.color = color;
        renderer.sortingOrder = sortingOrder;
    }

    private static Sprite GetTruckSprite()
    {
        if (truckSprite == null)
        {
            Texture2D texture = Texture2D.whiteTexture;
            truckSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                texture.width);
        }

        return truckSprite;
    }
}
