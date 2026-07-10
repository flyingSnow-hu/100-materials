using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 迷宫建造器 - 挂载到场景空物体上，自动生成迷宫并用 Cube 搭建墙壁
/// 每个墙段长度 1m，高度 2m，厚度 0.05m
/// </summary>
public class Maze : MonoBehaviour
{
    public static Maze Instance { get; private set; }

    [Header("迷宫参数")]
    [Tooltip("3=三角形, 4=正方形, 6=六边形")]
    public int sideCount = 4;
    [Tooltip("边长：正方形=边长, 三角形=大三角形边分点数, 六边形=半径")]
    public int sideLength = 10;
    [Tooltip("随机种子，0表示随机")]
    public int randomSeed = 0;
    [Tooltip("分叉度 0~1：0=广度优先(均匀分叉)，1=深度优先(长走廊)")]
    [Range(0f, 1f)]
    public float branching = 0.5f;

    [Header("墙壁参数")]
    [Tooltip("墙壁长度（米）")]
    public float wallLength = 1f;
    [Tooltip("墙壁高度（米）")]
    public float wallHeight = 2f;
    [Tooltip("墙壁厚度（米）")]
    public float wallThickness = 0.05f;

    [Header("材质")]
    public Material wallMaterial;
    public Material floorMaterial;

    [Header("路径绘制")]
    public Mesh pathMesh;
    public Material pathMaterial;

    [Header("地面")]
    public bool createFloor = true;

    private MazeData mazeData;
    private MazeCreator mazeCreator;
    private GameObject mazeContainer;
    private Vector3 hexWorldOffset;
    private Matrix4x4[] pathMatrices;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        BuildMaze();
    }

    [ContextMenu("Build Maze")]
    public void BuildMaze()
    {
        ClearMaze();

        mazeContainer = new GameObject("MazeContainer");
        mazeContainer.transform.SetParent(transform);

        mazeCreator = new MazeCreator();
        if (randomSeed != 0)
        {
            mazeCreator.SetSeed(randomSeed);
        }
        // mazeCreator.SetBranching(branching);
        mazeData = mazeCreator.CreateMaze(sideCount, sideLength, branching);

        ComputeHexWorldOffset();

        BuildWalls();
        BuildOuterWalls();

        if (createFloor)
        {
            BuildFloor();
        }

        // CachePathMatrices();
    }

    [ContextMenu("Clear Maze")]
    public void ClearMaze()
    {
        if (mazeContainer != null)
        {
            DestroyImmediate(mazeContainer);
        }
        pathMatrices = null;
    }

    /// <summary>
    /// 遍历所有节点，在未连通邻居之间建墙
    /// </summary>
    private void BuildWalls()
    {
        if (mazeData == null || mazeData.allNodes == null) return;

        Vector3 halfHeight = new Vector3(0, wallHeight * 0.5f, 0);
        HashSet<(int, int, int, int)> builtWalls = new HashSet<(int, int, int, int)>();

        foreach (MazeNode node in mazeData.allNodes)
        {
            for (int i = 0; i < node.neighbors.Length; i++)
            {
                MazeNode neighbor = node.neighbors[i];
                if (neighbor == null) continue;
                if (node.isConnected[i]) continue; // 已连通，不建墙

                var key = MakeWallKey(node.x, node.y, neighbor.x, neighbor.y);
                if (builtWalls.Contains(key)) continue;
                builtWalls.Add(key);

                Vector3 posA = GetNodeWorldPos(node);
                Vector3 posB = GetNodeWorldPos(neighbor);
                Vector3 wallPos = (posA + posB) * 0.5f + halfHeight;
                Vector3 dir = (posB - posA).normalized;
                Quaternion rot = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(0, 90, 0);

                CreateWall(wallPos, rot, wallLength);
            }
        }
    }

    /// <summary>
    /// 根据网格类型搭建外部边界墙
    /// </summary>
    private void BuildOuterWalls()
    {
        if (mazeData == null || mazeData.nodes == null) return;

        if (mazeData.sideCount == 4)
            BuildSquareOuterWalls();
        else if (mazeData.sideCount == 3)
            BuildTriangleOuterWalls();
        else if (mazeData.sideCount == 6)
            BuildHexOuterWalls();
    }

    private void BuildSquareOuterWalls()
    {
        int N = mazeData.sideLength;
        Vector3 halfHeight = new Vector3(0, wallHeight * 0.5f, 0);
        MazeNode start = mazeData.startNode;
        MazeNode end = mazeData.endNode;

        // 底边和顶边
        for (int x = 0; x < N; x++)
        {
            MazeNode node = mazeData.nodes[x, 0];
            if (node != null && node != start && node != end)
            {
                Vector3 pos = GetNodeWorldPos(node) - new Vector3(0, 0, wallLength * 0.5f) + halfHeight;
                CreateWall(pos, Quaternion.Euler(0, 90, 0), wallLength);
            }

            node = mazeData.nodes[x, N - 1];
            if (node != null && node != start && node != end)
            {
                Vector3 pos = GetNodeWorldPos(node) + new Vector3(0, 0, wallLength * 0.5f) + halfHeight;
                CreateWall(pos, Quaternion.Euler(0, 90, 0), wallLength);
            }
        }

        // 左边和右边
        for (int y = 0; y < N; y++)
        {
            MazeNode node = mazeData.nodes[0, y];
            if (node != null && node != start && node != end)
            {
                Vector3 pos = GetNodeWorldPos(node) - new Vector3(wallLength * 0.5f, 0, 0) + halfHeight;
                CreateWall(pos, Quaternion.identity, wallLength);
            }

            node = mazeData.nodes[N - 1, y];
            if (node != null && node != start && node != end)
            {
                Vector3 pos = GetNodeWorldPos(node) + new Vector3(wallLength * 0.5f, 0, 0) + halfHeight;
                CreateWall(pos, Quaternion.identity, wallLength);
            }
        }
    }

    private void BuildTriangleOuterWalls()
    {
        int N = mazeData.sideLength;
        Vector3 halfHeight = new Vector3(0, wallHeight * 0.5f, 0);
        MazeNode start = mazeData.startNode;
        MazeNode end = mazeData.endNode;
        float sqrt3 = 1.7320508f;
        float h = wallLength * sqrt3 * 0.5f; // 行高

        // 底边 (y=0, 水平方向)
        for (int x = 0; x < N; x++)
        {
            MazeNode node = mazeData.nodes[x, 0];
            if (node != null && node != start && node != end)
            {
                // 边中点: (x*L + L/2, 0, 0)
                Vector3 edgeMid = new Vector3((x + 0.5f) * wallLength, 0, 0);
                Vector3 edgeDir = new Vector3(1, 0, 0);
                Quaternion rot = Quaternion.LookRotation(edgeDir, Vector3.up);
                CreateWall(edgeMid + halfHeight, rot, wallLength);
            }
        }

        // 左边 (x=0, 60°方向)
        Vector3 leftEdgeDir = new Vector3(0.5f, 0, sqrt3 * 0.5f);
        for (int y = 0; y < N; y++)
        {
            MazeNode node = mazeData.nodes[0, y];
            if (node != null && node != start && node != end)
            {
                // 边中点: (y*L/2 + L/4, 0, y*h + h/2)
                float wx = (y * 0.5f + 0.25f) * wallLength;
                float wz = y * h + h * 0.5f;
                Vector3 edgeMid = new Vector3(wx, 0, wz);
                Quaternion rot = Quaternion.LookRotation(leftEdgeDir, Vector3.up);
                CreateWall(edgeMid + halfHeight, rot, wallLength);
            }
        }

        // 斜边 (x+y=N-1, 120°方向)
        Vector3 diagEdgeDir = new Vector3(-0.5f, 0, sqrt3 * 0.5f);
        for (int x = 0; x < N; x++)
        {
            for (int y = 0; y < N; y++)
            {
                MazeNode node = mazeData.nodes[x, y];
                if (node == null || node.triangleCoord == null) continue;

                TriangleCoord tc = node.triangleCoord.Value;
                if (tc.orientation == TriangleOrientation.Up && tc.x + tc.y == N - 1)
                {
                    if (node == start || node == end) continue;

                    // 边中点: (x*L + y*L/2 + 0.75*L, 0, y*h + h/2)
                    float wx = (tc.x + tc.y * 0.5f + 0.75f) * wallLength;
                    float wz = tc.y * h + h * 0.5f;
                    Vector3 edgeMid = new Vector3(wx, 0, wz);
                    Quaternion rot = Quaternion.LookRotation(diagEdgeDir, Vector3.up);
                    CreateWall(edgeMid + halfHeight, rot, wallLength);
                }
            }
        }
    }
    private void BuildHexOuterWalls()
    {
        int R = mazeData.sideLength;
        Vector3 halfHeight = new Vector3(0, wallHeight * 0.5f, 0);
        MazeNode start = mazeData.startNode;
        MazeNode end = mazeData.endNode;

        for (int q = -R; q <= R; q++)
        {
            for (int r = -R; r <= R; r++)
            {
                HexCoord coord = new HexCoord(q, r);
                if (!coord.IsInsideRadius(R)) continue;

                (int col, int row) = coord.ToOffset();
                int ac = col + R;
                int ar = row + R;
                MazeNode node = mazeData.nodes[ac, ar];
                if (node == null) continue;

                for (int i = 0; i < node.neighbors.Length; i++)
                {
                    if (node.neighbors[i] == null)
                    {
                        if (node == start || node == end) continue;

                        (int dq, int dr) = HexCoord.Directions[i];
                        // 用邻居的真实六边形坐标反算世界位置
                        HexCoord neighborCoord = new HexCoord(q + dq, r + dr);
                        (int nCol, int nRow) = neighborCoord.ToOffset();
                        Vector3 from = GetNodeWorldPos(node);
                        Vector3 to = GetHexWorldPos(nCol, nRow);

                        Vector3 wallPos = (from + to) * 0.5f + halfHeight;
                        Vector3 wallDir = (to - from).normalized;
                        Quaternion rot = Quaternion.LookRotation(wallDir, Vector3.up)
                            * Quaternion.Euler(0, 90, 0);

                        CreateWall(wallPos, rot, wallLength);
                    }
                }
            }
        }
    }
    private void ComputeHexWorldOffset()
    {
        if (mazeData.sideCount != 6) return;

        int N = mazeData.sideLength;
        float sqrt3 = 1.7320508f;
        float hw = wallLength * 1.5f;
        float hh = wallLength * sqrt3;

        // 起点 HexCoord(-N, 0) 的偏移坐标
        HexCoord startCoord = new HexCoord(-N, 0);
        (int sc, int sr) = startCoord.ToOffset();

        float zStart = sr * hh;
        if (sc % 2 != 0) zStart += hh * 0.5f;

        hexWorldOffset = new Vector3(N * hw, 0, -zStart);
    }

    private void BuildFloor()
    {
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor";
        floor.transform.SetParent(mazeContainer.transform);

        Vector3 floorCenter = GetMazeCenter();
        float floorSize = CalcFloorSize();
        floor.transform.localScale = new Vector3(floorSize, 0.2f, floorSize);
        floor.transform.position = new Vector3(floorCenter.x, -0.1f, floorCenter.z);

        if (floorMaterial != null)
        {
            floor.GetComponent<Renderer>().material = floorMaterial;
        }
    }

    private Vector3 GetMazeCenter()
    {
        if (mazeData.sideCount == 4)
        {
            int N = mazeData.sideLength;
            return new Vector3((N - 1) * 0.5f * wallLength, 0, (N - 1) * 0.5f * wallLength);
        }
        else if (mazeData.sideCount == 3)
        {
            int N = mazeData.sideLength;
            float sqrt3 = 1.7320508f;
            float h = wallLength * sqrt3 * 0.5f;
            return new Vector3(N * 0.5f * wallLength, 0, N * 0.5f * h);
        }
        else
        {
            // 六边形几何中心在偏移后的坐标
            return new Vector3(mazeData.sideLength * 1.5f * wallLength, 0, hexWorldOffset.z);
        }
    }

    private float CalcFloorSize()
    {
        if (mazeData.sideCount == 4)
            return mazeData.sideLength * wallLength + wallLength;
        else if (mazeData.sideCount == 3)
        {
            int N = mazeData.sideLength;
            // float sqrt3 = 1.7320508f;
            return N * wallLength + wallLength;
        }
        else
        {
            // 地板大小 = 2 * 中心到最远点的距离 + 余量
            int N = mazeData.sideLength;
            float sqrt3 = 1.7320508f;
            float hw = wallLength * 1.5f;
            float hh = wallLength * sqrt3;
            float maxDist = Mathf.Max(N * hw, N * hh);
            return 2f * maxDist + wallLength * 2f;
        }
    }

    // ========== 坐标转世界坐标 ==========

    private Vector3 GetNodeWorldPos(MazeNode node)
    {
        if (node.squareCoord.HasValue)
        {
            return new Vector3(
                node.squareCoord.Value.x * wallLength,
                0,
                node.squareCoord.Value.y * wallLength
            );
        }
        else if (node.triangleCoord.HasValue)
        {
            TriangleCoord tc = node.triangleCoord.Value;
            float sqrt3 = 1.7320508f;
            float h = wallLength * sqrt3 * 0.5f; // 每行高度 = L * √3/2

            if (tc.orientation == TriangleOrientation.Up)
            {
                // 重心在斜坐标 (x+1/3, y+1/3)，世界坐标: sx*L + sy*L/2
                float wx = (tc.x + tc.y * 0.5f + 0.5f) * wallLength;
                float wz = (tc.y + 1f / 3f) * h;
                return new Vector3(wx, 0, wz);
            }
            else
            {
                // 重心在斜坐标 (x+2/3, y+2/3)
                float wx = (tc.x + tc.y * 0.5f + 1f) * wallLength;
                float wz = (tc.y + 2f / 3f) * h;
                return new Vector3(wx, 0, wz);
            }
        }
        else if (node.hexCoord.HasValue)
        {
            HexCoord hc = node.hexCoord.Value;
            (int col, int row) = hc.ToOffset();
            float sqrt3 = 1.7320508f;
            float hw = wallLength * 1.5f;
            float hh = wallLength * sqrt3;
            float x = col * hw + hexWorldOffset.x;
            float z = row * hh + hexWorldOffset.z;
            if (col % 2 != 0) z += hh * 0.5f;
            return new Vector3(x, 0, z);
        }

        return Vector3.zero;
    }

    /// <summary>
    /// 返回从起点到终点正确路线的世界坐标变换矩阵数组
    /// </summary>
    public Matrix4x4[] GetPathPosition()
    {
        if (mazeData == null || mazeData.solutionPath == null || mazeData.solutionPath.Count == 0)
            return new Matrix4x4[0];

        Matrix4x4[] result = new Matrix4x4[mazeData.solutionPath.Count];
        for (int i = 0; i < mazeData.solutionPath.Count; i++)
        {
            Vector3 pos = GetNodeWorldPos(mazeData.solutionPath[i]);
            result[i] = Matrix4x4.TRS(pos, Quaternion.identity, Vector3.one);
        }
        return result;
    }

    private Vector3 GetHexWorldPos(int col, int row)
    {
        float sqrt3 = 1.7320508f;
        float hw = wallLength * 1.5f;
        float hh = wallLength * sqrt3;
        float x = col * hw + hexWorldOffset.x;
        float z = row * hh + hexWorldOffset.z;
        if (col % 2 != 0) z += hh * 0.5f;
        return new Vector3(x, 0, z);
    }

    // ========== 工具方法 ==========

    private void CreateWall(Vector3 position, Quaternion rotation, float length)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = "Wall";
        wall.transform.SetParent(mazeContainer.transform);
        wall.transform.position = position;
        wall.transform.rotation = rotation;
        // Cube默认1x1x1，缩放得到：厚度0.05m × 高度2m × 长度1m
        wall.transform.localScale = new Vector3(wallThickness, wallHeight, length);

        if (wallMaterial != null)
        {
            wall.GetComponent<Renderer>().material = wallMaterial;
        }
    }

    /// <summary>
    /// 生成排序后的键，避免 (A,B) 和 (B,A) 重复建墙
    /// </summary>
    private (int, int, int, int) MakeWallKey(int x1, int y1, int x2, int y2)
    {
        if (x1 < x2 || (x1 == x2 && y1 < y2))
            return (x1, y1, x2, y2);
        else
            return (x2, y2, x1, y1);
    }

    // void LateUpdate()
    // {
    //     if (pathMesh == null || pathMaterial == null || pathMatrices == null || pathMatrices.Length == 0)
    //         return;
    //     Debug.Log($"Drawing {pathMatrices.Length} instances of {pathMesh.name}");
    //     Graphics.DrawMeshInstanced(pathMesh, 0, pathMaterial, pathMatrices);
    // }

    private void CachePathMatrices()
    {
        if (mazeData == null || mazeData.solutionPath == null || mazeData.solutionPath.Count == 0)
        {
            pathMatrices = null;
            return;
        }

        pathMatrices = new Matrix4x4[mazeData.solutionPath.Count];
        for (int i = 0; i < mazeData.solutionPath.Count; i++)
        {
            Vector3 pos = GetNodeWorldPos(mazeData.solutionPath[i]);
            pos.y += 0.5f;
            pathMatrices[i] = Matrix4x4.TRS(pos, Quaternion.identity, Vector3.one * 0.3f);
        }
    }

    void OnDrawGizmosSelected()
    {
        if (mazeData == null || mazeData.allNodes == null) return;

        Gizmos.color = Color.green;

        foreach (MazeNode node in mazeData.allNodes)
        {
            Vector3 pos = GetNodeWorldPos(node);
            Gizmos.DrawWireSphere(pos, 0.1f);

            for (int i = 0; i < node.neighbors.Length; i++)
            {
                MazeNode nb = node.neighbors[i];
                if (nb == null || !node.isConnected[i]) continue;
                Gizmos.DrawLine(pos, GetNodeWorldPos(nb));
            }
        }
    }
}