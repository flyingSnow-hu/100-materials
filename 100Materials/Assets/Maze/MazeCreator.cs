using System.Collections.Generic;
using System;

/// <summary>
/// 三角形朝向
/// </summary>
public enum TriangleOrientation
{
    Up = 0,   // 朝上 △
    Down = 1  // 朝下 ▽
}

/// <summary>
/// 三角形网格坐标系统
/// 大三角形左下角为 (0,0)，斜坐标系两轴夹角60°
/// 边界：x ≥ 0, y ≥ 0, x + y ≤ N - 1 (Up), x + y ≤ N - 2 (Down)
/// </summary>
public struct TriangleCoord
{
    public int x;
    public int y;
    public TriangleOrientation orientation;

    public TriangleCoord(int x, int y, TriangleOrientation orientation)
    {
        this.x = x;
        this.y = y;
        this.orientation = orientation;
    }

    /// <summary>
    /// 判断此坐标是否在边长为N的大三角形内部
    /// N = 大三角形每条边被分成N段
    /// </summary>
    public bool IsInside(int N)
    {
        if (x < 0 || y < 0) return false;

        if (orientation == TriangleOrientation.Up)
            return x + y <= N - 1;
        else
            return x + y <= N - 2;
    }

    /// <summary>
    /// 获取所有相邻三角形的坐标（最多3个）
    /// </summary>
    public List<TriangleCoord> GetNeighbors()
    {
        var neighbors = new List<TriangleCoord>(3);

        if (orientation == TriangleOrientation.Up)
        {
            // 左边：朝下 (x-1, y)
            neighbors.Add(new TriangleCoord(x - 1, y, TriangleOrientation.Down));
            // 下边：朝下 (x, y-1)
            neighbors.Add(new TriangleCoord(x, y - 1, TriangleOrientation.Down));
            // 斜边：朝下 (x, y)
            neighbors.Add(new TriangleCoord(x, y, TriangleOrientation.Down));
        }
        else
        {
            // 斜边：朝上 (x, y)
            neighbors.Add(new TriangleCoord(x, y, TriangleOrientation.Up));
            // 右边：朝上 (x+1, y)
            neighbors.Add(new TriangleCoord(x + 1, y, TriangleOrientation.Up));
            // 右下：朝上 (x, y+1)
            neighbors.Add(new TriangleCoord(x, y + 1, TriangleOrientation.Up));
        }

        return neighbors;
    }

    /// <summary>
    /// 判断两个三角形是否相邻（共享一条边）
    /// </summary>
    public static bool AreNeighbors(TriangleCoord a, TriangleCoord b)
    {
        foreach (var neighbor in a.GetNeighbors())
        {
            if (neighbor.x == b.x && neighbor.y == b.y && neighbor.orientation == b.orientation)
                return true;
        }
        return false;
    }

    public override string ToString()
    {
        string dir = orientation == TriangleOrientation.Up ? "▲" : "▼";
        return $"({x}, {y}, {dir})";
    }

    public override bool Equals(object obj)
    {
        return obj is TriangleCoord coord &&
               x == coord.x &&
               y == coord.y &&
               orientation == coord.orientation;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(x, y, orientation);
    }

    public static bool operator ==(TriangleCoord left, TriangleCoord right)
    {
        return left.x == right.x && left.y == right.y && left.orientation == right.orientation;
    }

    public static bool operator !=(TriangleCoord left, TriangleCoord right)
    {
        return !(left == right);
    }
}

/// <summary>
/// 六边形网格 - 轴向坐标 (Axial Coordinates)
/// 标准六边形坐标系统，满足 q + r + s = 0
/// </summary>
public struct HexCoord
{
    public int q;  // 第一轴（向右）
    public int r;  // 第二轴（向下偏左）

    public int s => -q - r;  // 第三轴（自动计算）

    public HexCoord(int q, int r)
    {
        this.q = q;
        this.r = r;
    }

    public static HexCoord Zero => new HexCoord(0, 0);

    /// <summary>
    /// 判断是否在半径为 R 的正六边形地图范围内
    /// R 是从中心到边界的距离，总个数 = 1 + 3R(R+1)
    /// </summary>
    public bool IsInsideRadius(int R)
    {
        return CenterDistance() <= R;
    }

    /// <summary>
    /// 判断是否在矩形六边形地图范围内（偏移坐标）
    /// </summary>
    public bool IsInsideRect(int width, int height)
    {
        return q >= 0 && q < width && r >= 0 && r < height;
    }

    /// <summary>
    /// 六个方向的偏移量 (dq, dr)
    /// </summary>
    public static readonly (int dq, int dr)[] Directions = new (int, int)[]
    {
        ( 1,  0),  // 右
        ( 1, -1),  // 右下
        ( 0, -1),  // 左下
        (-1,  0),  // 左
        (-1,  1),  // 左上
        ( 0,  1),  // 右上
    };

    /// <summary>
    /// 获取所有6个邻居坐标
    /// </summary>
    public List<HexCoord> GetNeighbors()
    {
        var neighbors = new List<HexCoord>(6);
        foreach (var (dq, dr) in Directions)
        {
            neighbors.Add(new HexCoord(q + dq, r + dr));
        }
        return neighbors;
    }

    /// <summary>
    /// 判断两个六边形是否相邻（距离为1）
    /// </summary>
    public static bool AreNeighbors(HexCoord a, HexCoord b)
    {
        return Distance(a, b) == 1;
    }

    /// <summary>
    /// 计算两个六边形之间的步数距离
    /// </summary>
    public static int Distance(HexCoord a, HexCoord b)
    {
        return (Math.Abs(a.q - b.q) + Math.Abs(a.r - b.r) + Math.Abs(a.s - b.s)) / 2;
    }

    /// <summary>
    /// 到原点的距离
    /// </summary>
    public int CenterDistance()
    {
        return Distance(this, Zero);
    }

    /// <summary>
    /// 转成偏移坐标（点y排列：奇数列偏移）用于数组存储
    /// </summary>
    public (int col, int row) ToOffset()
    {
        int col = q;
        int row = r + (q - (q & 1)) / 2;
        return (col, row);
    }

    /// <summary>
    /// 从偏移坐标（点y）创建轴向坐标
    /// </summary>
    public static HexCoord FromOffset(int col, int row)
    {
        int q = col;
        int r = row - (col - (col & 1)) / 2;
        return new HexCoord(q, r);
    }

    public override string ToString() => $"({q}, {r}, {s})";
    public override bool Equals(object obj) => obj is HexCoord c && q == c.q && r == c.r;
    public override int GetHashCode() => HashCode.Combine(q, r);
    public static bool operator ==(HexCoord a, HexCoord b) => a.q == b.q && a.r == b.r;
    public static bool operator !=(HexCoord a, HexCoord b) => !(a == b);
}

/// <summary>
/// 正方形网格坐标 (x, y)
/// </summary>
public struct SquareCoord
{
    public int x;
    public int y;

    public SquareCoord(int x, int y)
    {
        this.x = x;
        this.y = y;
    }

    /// <summary>
    /// 判断是否在 width × height 的矩形内部
    /// </summary>
    public bool IsInside(int width, int height)
    {
        return x >= 0 && x < width && y >= 0 && y < height;
    }

    /// <summary>
    /// 四个方向：右、下、左、上
    /// </summary>
    public static readonly (int dx, int dy)[] Directions = new (int, int)[]
    {
        ( 1,  0),  // 右
        ( 0,  1),  // 下
        (-1,  0),  // 左
        ( 0, -1),  // 上
    };

    /// <summary>
    /// 获取所有4个邻居坐标
    /// </summary>
    public List<SquareCoord> GetNeighbors()
    {
        var neighbors = new List<SquareCoord>(4);
        foreach (var (dx, dy) in Directions)
        {
            neighbors.Add(new SquareCoord(x + dx, y + dy));
        }
        return neighbors;
    }

    /// <summary>
    /// 判断两个正方形是否相邻
    /// </summary>
    public static bool AreNeighbors(SquareCoord a, SquareCoord b)
    {
        int dx = Math.Abs(a.x - b.x);
        int dy = Math.Abs(a.y - b.y);
        return dx + dy == 1;
    }

    public override string ToString() => $"({x}, {y})";
    public override bool Equals(object obj) => obj is SquareCoord c && x == c.x && y == c.y;
    public override int GetHashCode() => HashCode.Combine(x, y);
    public static bool operator ==(SquareCoord a, SquareCoord b) => a.x == b.x && a.y == b.y;
    public static bool operator !=(SquareCoord a, SquareCoord b) => !(a == b);
}

/// <summary>
/// 迷宫节点，每个节点对应网格中的一个格子
/// 节点的邻居连接关系保存在这里
/// </summary>
public class MazeNode
{
    public MazeNode[] neighbors;
    public bool[] isConnected;
    public int x;
    public int y;

    public int sideCount;
    public bool isVisited;

    // 不同网格的坐标（只有一种有效，根据 sideCount 决定）
    public TriangleCoord? triangleCoord;
    public SquareCoord? squareCoord;
    public HexCoord? hexCoord;

    public MazeNode(int sideCount = 6)
    {
        this.sideCount = sideCount;
        neighbors = new MazeNode[sideCount];
        isConnected = new bool[sideCount];
        isVisited = false;

        for (int i = 0; i < sideCount; i++)
        {
            isConnected[i] = false;
        }
    }

    /// <summary>
    /// 判断两个节点是否相邻且连通
    /// </summary>
    public static bool AreNeighbors(MazeNode node1, MazeNode node2)
    {
        for (int i = 0; i < node1.neighbors.Length; i++)
        {
            if (node1.neighbors[i] == node2)
            {
                return node1.isConnected[i];
            }
        }
        return false;
    }
}

/// <summary>
/// 迷宫数据结构
/// sideCount = 每个节点的邻边数：
///   3 = 三角形网格
///   4 = 正方形网格
///   6 = 六边形网格
/// sideLength = 地图边长，对三角形/正方形是边的分点数，对六边形是半径
/// </summary>
public class MazeData
{
    public MazeNode startNode;
    public MazeNode endNode;
    public int sideLength;
    public int sideCount;

    // 存储所有节点（矩形存储便于查找）
    public MazeNode[,] nodes;

    // 所有节点的平铺列表（用于遍历，三角形网格需要此字段）
    public List<MazeNode> allNodes;

    // 总节点个数
    public int totalNodes;

    // 从起点到终点的正确路线
    public List<MazeNode> solutionPath;

    public MazeData(int sideCount = 6, int sideLength = 10)
    {
        if (sideCount != 3 && sideCount != 4 && sideCount != 6)
        {
            throw new System.ArgumentException("sideCount must be 3, 4, or 6.");
        }
        this.sideCount = sideCount;
        this.sideLength = sideLength;
        totalNodes = 0;
        allNodes = new List<MazeNode>();
    }
}

/// <summary>
/// 迷宫生成器 - 使用随机深度优先（回溯算法）生成完美迷宫
/// </summary>
public class MazeCreator
{
    private System.Random random = new System.Random();

    /// <summary>
    /// 创建迷宫
    /// sideCount = 3三角形, 4正方形, 6六边形
    /// sideLength = 边长，三角形：大三角形边的分点数；正方形：边长；六边形：半径
    /// </summary>
    public MazeData CreateMaze(int sideCount, int sideLength)
    {
        MazeData maze = new MazeData(sideCount, sideLength);

        // 第一步：根据网格类型生成所有节点并建立邻接关系
        GenerateGrid(maze);

        // 如果没有节点，直接返回
        if (maze.totalNodes == 0)
            return maze;

        // 设置起点和终点（起点在角落，终点在对面角落）
        SetStartEnd(maze);

        // 选择起始节点为起点
        MazeNode start = maze.startNode;
        start.isVisited = true;

        // 初始化一个栈（链表），用于存储待处理节点
        Stack<MazeNode> stack = new Stack<MazeNode>();
        stack.Push(start);

        // 随机选择一个节点出栈，标记为已访问，随机加入未访问的邻居节点，并把他们之间标记为已连接
        // 重复直到链表为空
        while (stack.Count > 0)
        {
            MazeNode current = stack.Pop();

            // 获取所有未访问的邻居
            List<int> unvisitedNeighbors = GetUnvisitedNeighborIndices(current);

            if (unvisitedNeighbors.Count > 0)
            {
                // 将当前节点重新压回栈
                stack.Push(current);

                // 随机选择一个未访问邻居
                int randomIndex = random.Next(unvisitedNeighbors.Count);
                int neighborIdx = unvisitedNeighbors[randomIndex];
                MazeNode neighbor = current.neighbors[neighborIdx];

                // 标记连接关系
                current.isConnected[neighborIdx] = true;
                int reverseIdx = GetReverseNeighborIndex(current, neighbor);
                neighbor.isConnected[reverseIdx] = true;

                // 标记邻居已访问
                neighbor.isVisited = true;

                // 将邻居压入栈
                stack.Push(neighbor);
            }
        }

        // 用DFS搜索从起点到终点的正确路线
        maze.solutionPath = FindSolutionPath(maze);

        return maze;
    }

    /// <summary>
    /// DFS搜索从起点到终点的正确路线
    /// </summary>
    private List<MazeNode> FindSolutionPath(MazeData maze)
    {
        List<MazeNode> path = new List<MazeNode>();
        if (maze.startNode == null || maze.endNode == null)
            return path;

        // 重置所有节点的访问状态
        foreach (MazeNode node in maze.allNodes)
        {
            node.isVisited = false;
        }

        Stack<MazeNode> stack = new Stack<MazeNode>();
        stack.Push(maze.startNode);
        maze.startNode.isVisited = true;

        while (stack.Count > 0)
        {
            MazeNode current = stack.Peek();

            if (current == maze.endNode)
            {
                // 找到终点，栈中就是路径
                path.AddRange(stack);
                path.Reverse();
                return path;
            }

            // 找下一个未访问的连通邻居
            bool found = false;
            for (int i = 0; i < current.neighbors.Length; i++)
            {
                if (current.isConnected[i] && current.neighbors[i] != null
                    && !current.neighbors[i].isVisited)
                {
                    current.neighbors[i].isVisited = true;
                    stack.Push(current.neighbors[i]);
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                stack.Pop();
            }
        }

        return path;
    }

    /// <summary>
    /// 根据网格类型生成网格拓扑
    /// </summary>
    private void GenerateGrid(MazeData maze)
    {
        int N = maze.sideLength;

        if (maze.sideCount == 3)
        {
            // 三角形网格：大三角形，每条边N等分，共 N² 个小三角形
            maze.nodes = new MazeNode[N, N];
            maze.allNodes.Clear();
            int count = 0;

            // Down三角形用字典存储（因为和Up三角形共享(x,y)坐标）
            Dictionary<(int, int), MazeNode> downNodes = new Dictionary<(int, int), MazeNode>();

            // 先创建所有节点
            for (int x = 0; x < N; x++)
            {
                for (int y = 0; y < N; y++)
                {
                    // Up三角形
                    TriangleCoord upCoord = new TriangleCoord(x, y, TriangleOrientation.Up);
                    if (upCoord.IsInside(N))
                    {
                        MazeNode node = new MazeNode(3);
                        node.x = x;
                        node.y = y;
                        node.triangleCoord = upCoord;
                        maze.nodes[x, y] = node;
                        maze.allNodes.Add(node);
                        count++;
                    }

                    // Down三角形
                    TriangleCoord downCoord = new TriangleCoord(x, y, TriangleOrientation.Down);
                    if (downCoord.IsInside(N))
                    {
                        MazeNode node = new MazeNode(3);
                        node.x = x;
                        node.y = y;
                        node.triangleCoord = downCoord;
                        downNodes[(x, y)] = node;
                        maze.allNodes.Add(node);
                        count++;
                    }
                }
            }

            maze.totalNodes = count;

            // 建立Up三角形的邻居连接
            for (int x = 0; x < N; x++)
            {
                for (int y = 0; y < N; y++)
                {
                    MazeNode node = maze.nodes[x, y];
                    if (node == null || node.triangleCoord == null) continue;

                    TriangleCoord coord = node.triangleCoord.Value;
                    List<TriangleCoord> neighbors = coord.GetNeighbors();

                    for (int i = 0; i < neighbors.Count; i++)
                    {
                        TriangleCoord nCoord = neighbors[i];
                        if (!nCoord.IsInside(N)) continue;

                        if (nCoord.orientation == TriangleOrientation.Up)
                        {
                            node.neighbors[i] = maze.nodes[nCoord.x, nCoord.y];
                        }
                        else
                        {
                            downNodes.TryGetValue((nCoord.x, nCoord.y), out node.neighbors[i]);
                        }
                    }
                }
            }

            // 建立Down三角形的邻居连接
            foreach (var kvp in downNodes)
            {
                MazeNode node = kvp.Value;
                TriangleCoord coord = node.triangleCoord.Value;
                List<TriangleCoord> neighbors = coord.GetNeighbors();

                for (int i = 0; i < neighbors.Count; i++)
                {
                    TriangleCoord nCoord = neighbors[i];
                    if (!nCoord.IsInside(N)) continue;

                    if (nCoord.orientation == TriangleOrientation.Up)
                    {
                        node.neighbors[i] = maze.nodes[nCoord.x, nCoord.y];
                    }
                    else
                    {
                        downNodes.TryGetValue((nCoord.x, nCoord.y), out node.neighbors[i]);
                    }
                }
            }
        }
        else if (maze.sideCount == 4)
        {
            // 正方形网格：N × N 个正方形
            maze.nodes = new MazeNode[N, N];
            int count = 0;

            // 创建所有节点
            for (int x = 0; x < N; x++)
            {
                for (int y = 0; y < N; y++)
                {
                    MazeNode node = new MazeNode(4);
                    node.x = x;
                    node.y = y;
                    node.squareCoord = new SquareCoord(x, y);
                    maze.nodes[x, y] = node;
                    maze.allNodes.Add(node);
                    count++;
                }
            }

            maze.totalNodes = count;

            // 建立邻居连接
            for (int x = 0; x < N; x++)
            {
                for (int y = 0; y < N; y++)
                {
                    MazeNode node = maze.nodes[x, y];
                    SquareCoord coord = node.squareCoord.Value;
                    List<SquareCoord> neighbors = coord.GetNeighbors();

                    for (int i = 0; i < neighbors.Count; i++)
                    {
                        SquareCoord nCoord = neighbors[i];
                        if (nCoord.IsInside(N, N))
                        {
                            node.neighbors[i] = maze.nodes[nCoord.x, nCoord.y];
                        }
                    }
                }
            }
        }
        else if (maze.sideCount == 6)
        {
            // 六边形网格：半径为N的正六边形
            int size = 2 * N + 1;
            maze.nodes = new MazeNode[size, size];  // 偏移坐标存储
            int count = 0;

            // 创建所有节点
            for (int q = -N; q <= N; q++)
            {
                for (int r = -N; r <= N; r++)
                {
                    HexCoord coord = new HexCoord(q, r);
                    if (coord.IsInsideRadius(N))
                    {
                        (int col, int row) = coord.ToOffset();
                        int arrayCol = col + N;  // 偏移到非负索引
                        int arrayRow = row + N;
                        MazeNode node = new MazeNode(6);
                    node.x = col;
                    node.y = row;
                    node.hexCoord = coord;
                    maze.nodes[arrayCol, arrayRow] = node;
                    maze.allNodes.Add(node);
                    count++;
                    }
                }
            }

            maze.totalNodes = count;

            // 建立邻居连接
            for (int q = -N; q <= N; q++)
            {
                for (int r = -N; r <= N; r++)
                {
                    HexCoord coord = new HexCoord(q, r);
                    if (!coord.IsInsideRadius(N)) continue;

                    (int col, int row) = coord.ToOffset();
                    int arrayCol = col + N;
                    int arrayRow = row + N;
                    MazeNode node = maze.nodes[arrayCol, arrayRow];

                    List<HexCoord> neighbors = coord.GetNeighbors();

                    for (int i = 0; i < neighbors.Count; i++)
                    {
                        HexCoord nCoord = neighbors[i];
                        if (nCoord.IsInsideRadius(N))
                        {
                            (int nCol, int nRow) = nCoord.ToOffset();
                            int nArrayCol = nCol + N;
                            int nArrayRow = nRow + N;
                            node.neighbors[i] = maze.nodes[nArrayCol, nArrayRow];
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    /// 获取当前节点所有未访问邻居的索引
    /// </summary>
    private List<int> GetUnvisitedNeighborIndices(MazeNode node)
    {
        List<int> indices = new List<int>();

        for (int i = 0; i < node.neighbors.Length; i++)
        {
            MazeNode neighbor = node.neighbors[i];
            if (neighbor != null && !neighbor.isVisited)
            {
                indices.Add(i);
            }
        }

        return indices;
    }

    /// <summary>
    /// 在邻居节点中找到指向当前节点的索引
    /// </summary>
    private int GetReverseNeighborIndex(MazeNode from, MazeNode to)
    {
        for (int i = 0; i < to.neighbors.Length; i++)
        {
            if (to.neighbors[i] == from)
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>
    /// 找到网格中第一个有效节点
    /// </summary>
    private MazeNode FindFirstNode(MazeData maze)
    {
        for (int i = 0; i < maze.nodes.GetLength(0); i++)
        {
            for (int j = 0; j < maze.nodes.GetLength(1); j++)
            {
                if (maze.nodes[i, j] != null)
                    return maze.nodes[i, j];
            }
        }
        return null;
    }

    /// <summary>
    /// 设置起点和终点
    /// 起点在角落，终点在对面角落
    /// </summary>
    private void SetStartEnd(MazeData maze)
    {
        int N = maze.sideLength;

        if (maze.sideCount == 3)
        {
            // 三角形：起点(0,0,Up)左下角，终点(0,N-1,Up)顶点
            maze.startNode = maze.nodes[0, 0];

            // 找最远点（顶点）
            for (int x = 0; x < N; x++)
            {
                for (int y = 0; y < N; y++)
                {
                    if (maze.nodes[x, y] != null && x + y == N - 1)
                    {
                        maze.endNode = maze.nodes[x, y];
                        return;
                    }
                }
            }
        }
        else if (maze.sideCount == 4)
        {
            // 正方形：起点(0,0)，终点(N-1,N-1)
            maze.startNode = maze.nodes[0, 0];
            maze.endNode = maze.nodes[N - 1, N - 1];
        }
        else if (maze.sideCount == 6)
        {
            // 六边形：起点(-R,0)左角，终点(R,0)右角（左右对角）
            HexCoord startCoord = new HexCoord(-N, 0);
            HexCoord endCoord = new HexCoord(N, 0);

            (int sCol, int sRow) = startCoord.ToOffset();
            (int eCol, int eRow) = endCoord.ToOffset();

            int arrayCol = sCol + N;
            int arrayRow = sRow + N;
            maze.startNode = maze.nodes[arrayCol, arrayRow];

            arrayCol = eCol + N;
            arrayRow = eRow + N;
            maze.endNode = maze.nodes[arrayCol, arrayRow];
        }
    }

    /// <summary>
    /// 设置随机种子用于调试
    /// </summary>
    public void SetSeed(int seed)
    {
        random = new System.Random(seed);
    }
}