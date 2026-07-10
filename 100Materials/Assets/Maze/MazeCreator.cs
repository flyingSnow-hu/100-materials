using System.Collections.Generic;
using System;

public class MazeCreator
{
    private System.Random random = new System.Random();

    public MazeData CreateMaze(int sideCount, int sideLength, float branching)
    {
        MazeData maze = new MazeData(sideCount, sideLength);

        GenerateGrid(maze);

        if (maze.totalNodes == 0)
            return maze;

        SetStartEnd(maze);

        List<MazeNode> frontier = new List<MazeNode>();

        MazeNode start = maze.allNodes[random.Next(maze.totalNodes)];
        start.isVisited = true;
        frontier.Add(start);

        while (frontier.Count > 0)
        {
            int idx;
            float r = (float)random.NextDouble();
            if (r < branching)
                idx = frontier.Count - 1;
            else
                idx = 0;

            MazeNode current = frontier[idx];
            frontier.RemoveAt(idx);

            List<int> unvisitedNeighbors = GetUnvisitedNeighborIndices(current);

            foreach (int neighborIdx in unvisitedNeighbors)
            {
                MazeNode neighbor = current.neighbors[neighborIdx];
                if (neighbor.isVisited) continue;

                current.isConnected[neighborIdx] = true;
                int reverseIdx = GetReverseNeighborIndex(current, neighbor);
                neighbor.isConnected[reverseIdx] = true;

                neighbor.isVisited = true;
                frontier.Add(neighbor);
            }
        }

        maze.solutionPath = FindSolutionPath(maze);

        return maze;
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
                        {
                            node.neighbors[i] = maze.nodes[nCoord.x, nCoord.y];
                        }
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