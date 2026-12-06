using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PolygonCollider2D))]
public class RoomDarkOverlay : MonoBehaviour
{
    [Header("Darkness Overlay")]
    [Tooltip("Color of the dark overlay (set Alpha to 1 for pure black, or lower for dim shadow)")]
    public Color darkColor = new Color(0f, 0f, 0f, 0.92f);

    [Tooltip("Leave false so the room starts dark until the player enters")]
    public bool startRevealed = false;

    [Tooltip("How fast the darkness fades in/out (0 = instant)")]
    public float fadeSpeed = 10f;

    [Header("Sorting")]
    [Tooltip("Sorting layer for the darkness overlay")]
    public string sortingLayerName = "Default";

    [Tooltip("Sorting order above room floor/props, below UI")]
    public int sortingOrder = 20;

    private PolygonCollider2D roomPolygon;
    private MeshRenderer overlayRenderer;
    private MeshFilter overlayMeshFilter;
    private Material overlayMaterial;
    private bool isRevealed;
    private float currentAlpha;

    void Awake()
    {
        roomPolygon = GetComponent<PolygonCollider2D>();
        roomPolygon.isTrigger = true;

        isRevealed = startRevealed;
        currentAlpha = isRevealed ? 0f : darkColor.a;

        CreateOrUpdatePolygonOverlay();
        ApplyAlpha(currentAlpha);
    }

    void Update()
    {
        if (overlayRenderer == null) return;

        float targetAlpha = isRevealed ? 0f : darkColor.a;

        if (fadeSpeed <= 0f)
        {
            currentAlpha = targetAlpha;
        }
        else
        {
            currentAlpha = Mathf.MoveTowards(currentAlpha, targetAlpha, fadeSpeed * Time.deltaTime);
        }

        ApplyAlpha(currentAlpha);
    }

    private void CreateOrUpdatePolygonOverlay()
    {
        Transform existing = transform.Find("RoomDarknessPolygonOverlay");
        GameObject overlayObj;

        if (existing != null)
        {
            overlayObj = existing.gameObject;
        }
        else
        {
            overlayObj = new GameObject("RoomDarknessPolygonOverlay");
            overlayObj.transform.SetParent(transform, false);
        }

        overlayObj.transform.localPosition = Vector3.zero;
        overlayObj.transform.localRotation = Quaternion.identity;
        overlayObj.transform.localScale = Vector3.one;

        overlayMeshFilter = overlayObj.GetComponent<MeshFilter>();
        if (overlayMeshFilter == null)
        {
            overlayMeshFilter = overlayObj.AddComponent<MeshFilter>();
        }

        overlayRenderer = overlayObj.GetComponent<MeshRenderer>();
        if (overlayRenderer == null)
        {
            overlayRenderer = overlayObj.AddComponent<MeshRenderer>();
        }

        if (overlayMaterial == null)
        {
            Shader spriteShader = Shader.Find("Sprites/Default");
            overlayMaterial = new Material(spriteShader != null ? spriteShader : Shader.Find("Unlit/Color"));
        }

        overlayRenderer.sharedMaterial = overlayMaterial;
        overlayRenderer.sortingLayerName = sortingLayerName;
        overlayRenderer.sortingOrder = sortingOrder;

        Mesh mesh = BuildMeshFromPolygon(roomPolygon);
        overlayMeshFilter.sharedMesh = mesh;
    }

    private static Mesh BuildMeshFromPolygon(PolygonCollider2D poly)
    {
        Mesh mesh = new Mesh();
        mesh.name = "RoomPolygonDarknessMesh";

        if (poly == null || poly.pathCount == 0)
        {
            return mesh;
        }

        List<Vector3> allVertices = new List<Vector3>();
        List<int> allTriangles = new List<int>();

        for (int p = 0; p < poly.pathCount; p++)
        {
            Vector2[] path = poly.GetPath(p);
            if (path == null || path.Length < 3) continue;

            List<int> pathTriangles = TriangulatePolygon2D(path);
            if (pathTriangles.Count == 0) continue;

            int vertexOffset = allVertices.Count;
            for (int i = 0; i < path.Length; i++)
            {
                allVertices.Add(new Vector3(path[i].x, path[i].y, 0f));
            }

            for (int i = 0; i < pathTriangles.Count; i++)
            {
                allTriangles.Add(pathTriangles[i] + vertexOffset);
            }
        }

        mesh.SetVertices(allVertices);
        mesh.SetTriangles(allTriangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        return mesh;
    }

    private static List<int> TriangulatePolygon2D(Vector2[] points)
    {
        List<int> indices = new List<int>();
        int n = points.Length;
        if (n < 3) return indices;

        List<int> remaining = new List<int>(n);
        float signedArea = 0f;
        for (int i = 0; i < n; i++)
        {
            Vector2 a = points[i];
            Vector2 b = points[(i + 1) % n];
            signedArea += (a.x * b.y) - (b.x * a.y);
            remaining.Add(i);
        }

        bool isCCW = signedArea > 0f;
        int guard = 0;
        int maxIterations = n * n;

        while (remaining.Count > 3 && guard < maxIterations)
        {
            guard++;
            bool earFound = false;

            for (int i = 0; i < remaining.Count; i++)
            {
                int prevIdx = remaining[(i - 1 + remaining.Count) % remaining.Count];
                int currIdx = remaining[i];
                int nextIdx = remaining[(i + 1) % remaining.Count];

                Vector2 a = points[prevIdx];
                Vector2 b = points[currIdx];
                Vector2 c = points[nextIdx];

                if (!IsConvex(a, b, c, isCCW)) continue;

                bool containsOtherPoint = false;
                for (int j = 0; j < remaining.Count; j++)
                {
                    int testIdx = remaining[j];
                    if (testIdx == prevIdx || testIdx == currIdx || testIdx == nextIdx) continue;

                    if (PointInTriangle(points[testIdx], a, b, c))
                    {
                        containsOtherPoint = true;
                        break;
                    }
                }

                if (containsOtherPoint) continue;

                indices.Add(prevIdx);
                indices.Add(currIdx);
                indices.Add(nextIdx);
                remaining.RemoveAt(i);
                earFound = true;
                break;
            }

            if (!earFound) break;
        }

        if (remaining.Count == 3)
        {
            indices.Add(remaining[0]);
            indices.Add(remaining[1]);
            indices.Add(remaining[2]);
        }

        return indices;
    }

    private static bool IsConvex(Vector2 a, Vector2 b, Vector2 c, bool isCCW)
    {
        float cross = ((b.x - a.x) * (c.y - a.y)) - ((b.y - a.y) * (c.x - a.x));
        return isCCW ? cross > 0f : cross < 0f;
    }

    private static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float area = 0.5f * (-b.y * c.x + a.y * (-b.x + c.x) + a.x * (b.y - c.y) + b.x * c.y);
        if (Mathf.Approximately(area, 0f)) return false;

        float sign = area < 0f ? -1f : 1f;
        float s = (a.y * c.x - a.x * c.y + (c.y - a.y) * p.x + (a.x - c.x) * p.y) * sign;
        float t = (a.x * b.y - a.y * b.x + (a.y - b.y) * p.x + (b.x - a.x) * p.y) * sign;

        return s >= 0f && t >= 0f && (s + t) <= 2f * area * sign;
    }

    private void ApplyAlpha(float alpha)
    {
        if (overlayRenderer == null || overlayMaterial == null) return;

        Color c = darkColor;
        c.a = Mathf.Clamp01(alpha);

        if (overlayMaterial.HasProperty("_Color"))
        {
            overlayMaterial.color = c;
        }

        overlayRenderer.enabled = c.a > 0.001f;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsPlayer(other))
        {
            isRevealed = true;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (IsPlayer(other))
        {
            isRevealed = false;
        }
    }

    private bool IsPlayer(Collider2D other)
    {
        return other.CompareTag("Player") || other.GetComponentInParent<PlayerController>() != null;
    }
}