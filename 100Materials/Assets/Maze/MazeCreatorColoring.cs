using System.Collections.Generic;
using System;

public class MazeCreatorColoring
{
    private System.Random random = new System.Random();

    public MazeData CreateMaze(int sideCount, int sideLength, int colorCount, float branching)
    {
        MazeData maze = new MazeData(sideCount, sideLength);

        GenerateGrid(maze);

        if (maze.totalNodes == 0)
            return maze;

        SetStartEnd(maze);

        ColorRegions(maze, colorCount, branching);

        ConnectInternalRegions(maze, colorCount);

        ConnectBetweenRegions(maze, colorCount);

        maze.solutionPath = FindSolutionPath(maze);

        return maze;
    }

    private void ColorRegions(MazeData maze, int colorCount, float branching)
    {
        colorCount = Math.Min(colorCount, maze.totalNodes);
        colorCount = Math.Max(colorCount, 1);

        List<MazeNode> seeds = PickSeeds(maze, colorCount);

        List<List<MazeNode>> colorFrontiers = new List<List<MazeNode>>(colorCount);
        for (int i = 0; i < colorCount; i++)
            colorFrontiers.Add(new List<MazeNode>());

        for (int i = 0; i < seeds.Count; i++)
        {
            seeds[i].color = i;
            seeds[i].isVisited = true;
            colorFrontiers[i].Add(seeds[i]);
        }

        int activeColors = colorCount;
        while (activeColors > 0)
        {
            for (int c = 0; c < colorCount; c++)
            {
                List<MazeNode> frontier = colorFrontiers[c];
                if (frontier.Count == 0) continue;

                int idx;
                float r = (float)random.NextDouble();
                if (r < branching)
                    idx = frontier.Count - 1;
                else
                    idx = 0;

                MazeNode current = frontier[idx];
                frontier.RemoveAt(idx);

                for (int i = 0; i < current.neighbors.Length; i++)
                {
                    MazeNode neighbor = current.neighbors[i];
                    if (neighbor == null || neighbor.isVisited) continue;

                    neighbor.color = c;
                    neighbor.isVisited = true;
                    frontier.Add(neighbor);
                }
            }

            activeColors = 0;
            for (int c = 0; c < colorCount; c++)
            {
                if (colorFrontiers[c].Count > 0) activeColors++;
            }
        }
    }

    private List<MazeNode> PickSeeds(MazeData maze, int colorCount)
    {
        List<MazeNode> seeds = new List<MazeNode>();
        HashSet<int> usedIndices = new HashSet<int>();

        while (seeds.Count < colorCount)
        {
            int idx = random.Next(maze.totalNodes);
            if (usedIndices.Add(idx))
            {
                seeds.Add(maze.allNodes[idx]);
            }
        }

        return seeds;
    }

    private void ConnectInternalRegions(MazeData maze, int colorCount)
    {
        for (int c = 0; c < colorCount; c++)
        {
            List<MazeNode> regionNodes = new List<MazeNode>();
            foreach (MazeNode node in maze.allNodes)
            {
                if (node.color == c)
                    regionNodes.Add(node);
            }

            if (regionNodes.Count == 0) continue;

            foreach (MazeNode node in regionNodes)
            {
                node.isVisited = false;
            }

            List<MazeNode> frontier = new List<MazeNode>();
            MazeNode start = regionNodes[0];
            start.isVisited = true;
            frontier.Add(start);

            while (frontier.Count > 0)
            {
                int idx = random.Next(frontier.Count);
                MazeNode current = frontier[idx];
                frontier.RemoveAt(idx);

                for (int i = 0; i < current.neighbors.Length; i++)
                {
                    MazeNode neighbor = current.neighbors[i];
                    if (neighbor == null || neighbor.color != c || neighbor.isVisited) continue;

                    current.isConnected[i] = true;
                    int reverseIdx = GetReverseNeighborIndex(current, neighbor);
                    neighbor.isConnected[reverseIdx] = true;

                    neighbor.isVisited = true;
                    frontier.Add(neighbor);
                }
            }
        }
    }

    private void ConnectBetweenRegions(MazeData maze, int colorCount)
    {
        Dictionary<(int, int), List<(MazeNode fromNode, MazeNode toNode, int fromIdx, int toIdx)>> borderEdgeMap =
            new Dictionary<(int, int), List<(MazeNode, MazeNode, int, int)>>();

        foreach (MazeNode node in maze.allNodes)
        {
            for (int i = 0; i < node.neighbors.Length; i++)
            {
                MazeNode neighbor = node.neighbors[i];
                if (neighbor == null) continue;
                if (node.color == neighbor.color) continue;
                if (node.isConnected[i]) continue;

                int minC = Math.Min(node.color, neighbor.color);
                int maxC = Math.Max(node.color, neighbor.color);
                var key = (minC, maxC);

                if (!borderEdgeMap.ContainsKey(key))
                    borderEdgeMap[key] = new List<(MazeNode, MazeNode, int, int)>();

                borderEdgeMap[key].Add((node, neighbor, i, GetReverseNeighborIndex(node, neighbor)));
            }
        }

        Dictionary<int, List<int>> adjGraph = new Dictionary<int, List<int>>();
        for (int c = 0; c < colorCount; c++)
        {
            adjGraph[c] = new List<int>();
        }
        foreach (var kvp in borderEdgeMap)
        {
            int c1 = kvp.Key.Item1;
            int c2 = kvp.Key.Item2;
            if (!adjGraph[c1].Contains(c2))
                adjGraph[c1].Add(c2);
            if (!adjGraph[c2].Contains(c1))
                adjGraph[c2].Add(c1);
        }

        List<int> colorPath = FindHamiltonianPath(adjGraph, colorCount);

        if (colorPath == null)
        {
            colorPath = BuildColorSpanningTree(adjGraph, colorCount);
        }

        HashSet<(int, int)> connectedPairs = new HashSet<(int, int)>();
        for (int i = 0; i < colorPath.Count - 1; i++)
        {
            int c1 = colorPath[i];
            int c2 = colorPath[i + 1];
            int minC = Math.Min(c1, c2);
            int maxC = Math.Max(c1, c2);
            connectedPairs.Add((minC, maxC));
        }

        foreach (var kvp in borderEdgeMap)
        {
            if (!connectedPairs.Contains(kvp.Key)) continue;

            var edges = kvp.Value;
            var chosen = edges[random.Next(edges.Count)];

            chosen.fromNode.isConnected[chosen.fromIdx] = true;
            chosen.toNode.isConnected[chosen.toIdx] = true;
        }
    }

    private List<int> FindHamiltonianPath(Dictionary<int, List<int>> adjGraph, int colorCount)
    {
        List<int> path = new List<int>();
        bool[] visited = new bool[colorCount];

        for (int start = 0; start < colorCount; start++)
        {
            path.Clear();
            for (int i = 0; i < colorCount; i++) visited[i] = false;

            if (HamiltonianDFS(start, adjGraph, colorCount, path, visited))
            {
                return new List<int>(path);
            }
        }

        return null;
    }

    private bool HamiltonianDFS(int current, Dictionary<int, List<int>> adjGraph, int colorCount,
        List<int> path, bool[] visited)
    {
        path.Add(current);
        visited[current] = true;

        if (path.Count == colorCount)
            return true;

        if (adjGraph.ContainsKey(current))
        {
            foreach (int next in adjGraph[current])
            {
                if (!visited[next])
                {
                    if (HamiltonianDFS(next, adjGraph, colorCount, path, visited))
                        return true;
                }
            }
        }

        path.RemoveAt(path.Count - 1);
        visited[current] = false;
        return false;
    }

    private List<int> BuildColorSpanningTree(Dictionary<int, List<int>> adjGraph, int colorCount)
    {
        List<int> result = new List<int>();
        bool[] inTree = new bool[colorCount];
        List<int> treeNodes = new List<int>();

        inTree[0] = true;
        treeNodes.Add(0);

        while (treeNodes.Count < colorCount)
        {
            bool found = false;
            for (int i = treeNodes.Count - 1; i >= 0; i--)
            {
                int node = treeNodes[i];
                if (!adjGraph.ContainsKey(node)) continue;

                List<int> neighbors = adjGraph[node];
                List<int> unvisited = new List<int>();
                foreach (int n in neighbors)
                {
                    if (!inTree[n]) unvisited.Add(n);
                }

                if (unvisited.Count > 0)
                {
                    int next = unvisited[random.Next(unvisited.Count)];
                    inTree[next] = true;
                    treeNodes.Add(next);

                    result.Add(node);
                    result.Add(next);
                    found = true;
                    break;
                }
            }

            if (!found) break;
        }

        List<int> path = new List<int>();
        if (result.Count >= 2)
        {
            path.Add(result[0]);
            for (int i = 1; i < result.Count; i += 2)
            {
                path.Add(result[i]);
            }
        }
        else
        {
            for (int i = 0; i < colorCount; i++)
                path.Add(i);
        }

        return path;
    }

    private List<MazeNode> FindSolutionPath(MazeData maze)
    {
        List<MazeNode> path = new List<MazeNode>();
        if (maze.startNode == null || maze.endNode == null)
            return path;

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
                path.AddRange(stack);
                path.Reverse();
                return path;
            }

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

    private void GenerateGrid(MazeData maze)
    {
        int N = maze.sideLength;

        if (maze.sideCount == 3)
        {
            maze.nodes = new MazeNode[N, N];
            maze.allNodes.Clear();
            int count = 0;

            Dictionary<(int, int), MazeNode> downNodes = new Dictionary<(int, int), MazeNode>();

            for (int x = 0; x < N; x++)
            {
                for (int y = 0; y < N; y++)
                {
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
                            node.neighbors[i] = maze.nodes[nCoord.x, nCoord.y];
                        else
                            downNodes.TryGetValue((nCoord.x, nCoord.y), out node.neighbors[i]);
                    }
                }
            }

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
                        node.neighbors[i] = maze.nodes[nCoord.x, nCoord.y];
                    else
                        downNodes.TryGetValue((nCoord.x, nCoord.y), out node.neighbors[i]);
                }
            }
        }
        else if (maze.sideCount == 4)
        {
            maze.nodes = new MazeNode[N, N];
            int count = 0;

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
                            node.neighbors[i] = maze.nodes[nCoord.x, nCoord.y];
                    }
                }
            }
        }
        else if (maze.sideCount == 6)
        {
            int size = 2 * N + 1;
            maze.nodes = new MazeNode[size, size];
            int count = 0;

            for (int q = -N; q <= N; q++)
            {
                for (int r = -N; r <= N; r++)
                {
                    HexCoord coord = new HexCoord(q, r);
                    if (coord.IsInsideRadius(N))
                    {
                        (int col, int row) = coord.ToOffset();
                        int arrayCol = col + N;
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

    private int GetReverseNeighborIndex(MazeNode from, MazeNode to)
    {
        for (int i = 0; i < to.neighbors.Length; i++)
        {
            if (to.neighbors[i] == from)
                return i;
        }
        return -1;
    }

    private void SetStartEnd(MazeData maze)
    {
        int N = maze.sideLength;

        if (maze.sideCount == 3)
        {
            maze.startNode = maze.nodes[0, 0];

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
            maze.startNode = maze.nodes[0, 0];
            maze.endNode = maze.nodes[N - 1, N - 1];
        }
        else if (maze.sideCount == 6)
        {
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

    public void SetSeed(int seed)
    {
        random = new System.Random(seed);
    }
}