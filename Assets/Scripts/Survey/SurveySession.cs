using System.Collections.Generic;
using UnityEngine;

public class SurveySession : MonoBehaviour
{
    public const string NeedPlacement = "Set your position before adding a point";

    const float MinSeparation = 0.4f;
    const float LinkReach = 1.5f;
    const string TooClose = "Move at least 0.4 m from the previous point.";
    const string NeedPoint = "Add a point first.";
    const string NoPoints = "No points yet. Add the first one where you stand.";
    const string NeedLinkTarget = "Stand on another point to link it.";
    const string AlreadyLinked = "These points are already linked.";

    [SerializeField] MapManager map;
    [SerializeField] GraphAligner aligner;

    readonly List<GraphPoint> points = new List<GraphPoint>(16);
    readonly List<GraphLink> links = new List<GraphLink>(16);

    string parentId;
    GraphLink lastLink;
    int nextNumber = 1;
    bool rough;

    public string Note { get; private set; }

    public string Summary { get; private set; } = NoPoints;

    public bool HasMap => GraphFile.Exists && points.Count > 0;

    public int PointCount => points.Count;

    public int RoomCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < points.Count; i++)
            {
                if (points[i].destination != 0)
                    count++;
            }

            return count;
        }
    }

    // Returns null when the map does not fit into one code.
    public QrModules CreateCode(int printedMillimeters)
    {
        return QrGraphCodec.Create(MapCode.Encode(points.ToArray(), links.ToArray(), printedMillimeters));
    }

    public void SetNote(string note)
    {
        Note = note;
    }

    void Start()
    {
        AdoptMap();
        rough = GraphFile.TryLoad(out GraphDocument document) && document.rough;
    }

    // Starts an empty map. The old file stays until the first point is added.
    public void BeginNew()
    {
        points.Clear();
        links.Clear();
        parentId = null;
        lastLink = null;
        nextNumber = 1;
        rough = true;
        Note = null;
        RefreshSummary();
        if (map != null)
            map.SetGraph(null, null);
    }

    // Lines the map up with the building if the starting wall was only aimed at by eye.
    // Returns false when the corridors do not show a clear direction.
    public bool Straighten()
    {
        if (!rough)
            return true;

        if (!MapStraightener.TryFindTurn(points, links, out float degrees))
            return false;

        MapStraightener.Turn(points, degrees);
        if (aligner != null)
            aligner.CompensateTurn(degrees);

        // Later points are added to the corrected map. They may refine the direction again.
        Commit(null);
        return true;
    }

    public void AddPoint(string requestedName, bool destination)
    {
        if (aligner == null || !aligner.TryGetViewerPosition(out Vector3 viewer))
        {
            Note = NeedPlacement;
            return;
        }

        GraphPoint parent = Find(parentId);
        if (parent != null && FlatSqr(viewer.x, viewer.z, parent.x, parent.z) < MinSeparation * MinSeparation)
        {
            Note = TooClose;
            return;
        }

        int number = nextNumber;
        string id = "n" + number;
        string name = string.IsNullOrWhiteSpace(requestedName) ? "Point " + number : requestedName.Trim();
        points.Add(new GraphPoint
        {
            id = id,
            name = name,
            x = viewer.x,
            z = viewer.z,
            destination = destination ? 1 : 0
        });

        if (parent != null)
            links.Add(new GraphLink { a = parent.id, b = id });

        parentId = id;
        nextNumber = number + 1;
        Commit(null);
    }

    public void BranchHere()
    {
        if (aligner == null || !aligner.TryGetViewerPosition(out Vector3 viewer))
        {
            Note = NeedPlacement;
            return;
        }

        if (points.Count == 0)
        {
            Note = NeedPoint;
            return;
        }

        string nearestId = points[0].id;
        float nearest = FlatSqr(viewer.x, viewer.z, points[0].x, points[0].z);
        for (int i = 1; i < points.Count; i++)
        {
            float sqr = FlatSqr(viewer.x, viewer.z, points[i].x, points[i].z);
            if (sqr < nearest)
            {
                nearest = sqr;
                nearestId = points[i].id;
            }
        }

        parentId = nearestId;
        Note = null;
        RefreshSummary();
    }

    // Joins the current point with the one the viewer stands on, which closes a loop in the map.
    public void LinkHere()
    {
        if (aligner == null || !aligner.TryGetViewerPosition(out Vector3 viewer))
        {
            Note = NeedPlacement;
            return;
        }

        if (Find(parentId) == null)
        {
            Note = NeedPoint;
            return;
        }

        string targetId = null;
        float nearest = LinkReach * LinkReach;
        for (int i = 0; i < points.Count; i++)
        {
            if (points[i].id == parentId)
                continue;

            float sqr = FlatSqr(viewer.x, viewer.z, points[i].x, points[i].z);
            if (sqr <= nearest)
            {
                nearest = sqr;
                targetId = points[i].id;
            }
        }

        if (targetId == null)
        {
            Note = NeedLinkTarget;
            return;
        }

        int count = links.Count;
        RememberLink(parentId, targetId);
        if (links.Count == count)
        {
            Note = AlreadyLinked;
            return;
        }

        string linked = "Linked " + NameOf(parentId) + " and " + NameOf(targetId) + ".";
        parentId = targetId;
        Commit(linked);
        lastLink = links[count];
    }

    public void Undo()
    {
        if (lastLink != null)
        {
            links.Remove(lastLink);
            parentId = lastLink.a;
            Commit(null);
            return;
        }

        if (points.Count == 0)
        {
            Note = NeedPoint;
            return;
        }

        string removed = points[points.Count - 1].id;
        points.RemoveAt(points.Count - 1);

        // The next point continues from the point the removed one was joined to, which may be a branch.
        string joinedTo = null;
        for (int i = links.Count - 1; i >= 0; i--)
        {
            GraphLink link = links[i];
            if (link.a != removed && link.b != removed)
                continue;

            joinedTo = link.a == removed ? link.b : link.a;
            links.RemoveAt(i);
        }

        if (Find(joinedTo) == null)
            joinedTo = points.Count > 0 ? points[points.Count - 1].id : null;

        parentId = joinedTo;
        Commit(null);
    }

    // Keeps the chosen room when the scanned map is the one that is already loaded.
    public void Load(MapScan scan)
    {
        if (!IsLoaded(scan))
            Replace(scan.points, scan.links);
    }

    bool IsLoaded(MapScan scan)
    {
        if (scan.points.Length != points.Count || scan.links.Length != links.Count)
            return false;

        const float Tolerance = 0.03f;
        for (int i = 0; i < points.Count; i++)
        {
            if (scan.points[i].name != points[i].name || scan.points[i].destination != points[i].destination
                || Mathf.Abs(scan.points[i].x - points[i].x) > Tolerance
                || Mathf.Abs(scan.points[i].z - points[i].z) > Tolerance)
                return false;
        }

        return true;
    }

    void Replace(GraphPoint[] loadedPoints, GraphLink[] loadedLinks)
    {
        rough = false;
        points.Clear();
        links.Clear();
        if (loadedPoints != null)
            points.AddRange(loadedPoints);
        if (loadedLinks != null)
            links.AddRange(loadedLinks);

        int max = 0;
        for (int i = 0; i < points.Count; i++)
        {
            int number = ParseNumber(points[i].id);
            if (number > max)
                max = number;
        }

        nextNumber = max + 1;
        parentId = points.Count > 0 ? points[points.Count - 1].id : null;
        Commit(null);
    }

    void AdoptMap()
    {
        points.Clear();
        links.Clear();
        if (map == null)
        {
            RefreshSummary();
            return;
        }

        IReadOnlyList<NavigationNode> nodes = map.AllNodes;
        int max = 0;
        for (int i = 0; i < nodes.Count; i++)
        {
            NavigationNode node = nodes[i];
            if (node == null || string.IsNullOrEmpty(node.id))
                continue;

            points.Add(new GraphPoint
            {
                id = node.id,
                name = node.name,
                x = node.position.x,
                z = node.position.z,
                destination = node.isDestination ? 1 : 0
            });

            int number = ParseNumber(node.id);
            if (number > max)
                max = number;

            List<NavigationEdge> edges = node.edges;
            if (edges == null)
                continue;

            for (int e = 0; e < edges.Count; e++)
            {
                if (edges[e] != null)
                    RememberLink(node.id, edges[e].targetNodeId);
            }
        }

        nextNumber = max + 1;
        parentId = points.Count > 0 ? points[points.Count - 1].id : null;
        RefreshSummary();
    }

    void Commit(string note)
    {
        GraphPoint[] pointArray = points.ToArray();
        GraphLink[] linkArray = links.ToArray();
        if (map != null)
            map.SetGraph(pointArray, linkArray);

        GraphFile.Save(pointArray, linkArray, rough);
        lastLink = null;
        Note = note;
        RefreshSummary();
    }

    void RefreshSummary()
    {
        if (points.Count == 0)
        {
            Summary = NoPoints;
            return;
        }

        Summary = points.Count + (points.Count == 1 ? " point" : " points") + " so far. The next joins " + NameOf(parentId) + ".";
    }

    string NameOf(string id)
    {
        GraphPoint point = Find(id);
        return point != null && !string.IsNullOrEmpty(point.name) ? point.name : id;
    }

    GraphPoint Find(string id)
    {
        if (string.IsNullOrEmpty(id))
            return null;

        for (int i = 0; i < points.Count; i++)
        {
            if (points[i].id == id)
                return points[i];
        }

        return null;
    }

    void RememberLink(string a, string b)
    {
        if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b) || a == b)
            return;

        for (int i = 0; i < links.Count; i++)
        {
            GraphLink link = links[i];
            if ((link.a == a && link.b == b) || (link.a == b && link.b == a))
                return;
        }

        links.Add(new GraphLink { a = a, b = b });
    }

    static int ParseNumber(string id)
    {
        if (string.IsNullOrEmpty(id) || id[0] != 'n')
            return 0;

        int number = 0;
        for (int i = 1; i < id.Length; i++)
        {
            char c = id[i];
            if (c < '0' || c > '9')
                return 0;

            number = number * 10 + (c - '0');
        }

        return number;
    }

    static float FlatSqr(float ax, float az, float bx, float bz)
    {
        float dx = ax - bx;
        float dz = az - bz;
        return dx * dx + dz * dz;
    }
}
