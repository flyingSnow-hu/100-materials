using System.Collections.Generic;
using System;

public enum TriangleOrientation
{
    Up = 0,
    Down = 1
}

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

    public bool IsInside(int N)
    {
        if (x < 0 || y < 0) return false;

        if (orientation == TriangleOrientation.Up)
            return x + y <= N - 1;
        else
            return x + y <= N - 2;
    }

    public List<TriangleCoord> GetNeighbors()
    {
        var neighbors = new List<TriangleCoord>(3);

        if (orientation == TriangleOrientation.Up)
        {
            neighbors.Add(new TriangleCoord(x - 1, y, TriangleOrientation.Down));
            neighbors.Add(new TriangleCoord(x, y - 1, TriangleOrientation.Down));
            neighbors.Add(new TriangleCoord(x, y, TriangleOrientation.Down));
        }
        else
        {
            neighbors.Add(new TriangleCoord(x, y, TriangleOrientation.Up));
            neighbors.Add(new TriangleCoord(x + 1, y, TriangleOrientation.Up));
            neighbors.Add(new TriangleCoord(x, y + 1, TriangleOrientation.Up));
        }

        return neighbors;
    }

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

public struct HexCoord
{
    public int q;
    public int r;

    public int s => -q - r;

    public HexCoord(int q, int r)
    {
        this.q = q;
        this.r = r;
    }

    public static HexCoord Zero => new HexCoord(0, 0);

    public bool IsInsideRadius(int R)
    {
        return CenterDistance() <= R;
    }

    public bool IsInsideRect(int width, int height)
    {
        return q >= 0 && q < width && r >= 0 && r < height;
    }

    public static readonly (int dq, int dr)[] Directions = new (int, int)[]
    {
        ( 1,  0),
        ( 1, -1),
        ( 0, -1),
        (-1,  0),
        (-1,  1),
        ( 0,  1),
    };

    public List<HexCoord> GetNeighbors()
    {
        var neighbors = new List<HexCoord>(6);
        foreach (var (dq, dr) in Directions)
        {
            neighbors.Add(new HexCoord(q + dq, r + dr));
        }
        return neighbors;
    }

    public static bool AreNeighbors(HexCoord a, HexCoord b)
    {
        return Distance(a, b) == 1;
    }

    public static int Distance(HexCoord a, HexCoord b)
    {
        return (Math.Abs(a.q - b.q) + Math.Abs(a.r - b.r) + Math.Abs(a.s - b.s)) / 2;
    }

    public int CenterDistance()
    {
        return Distance(this, Zero);
    }

    public (int col, int row) ToOffset()
    {
        int col = q;
        int row = r + (q - (q & 1)) / 2;
        return (col, row);
    }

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

public struct SquareCoord
{
    public int x;
    public int y;

    public SquareCoord(int x, int y)
    {
        this.x = x;
        this.y = y;
    }

    public bool IsInside(int width, int height)
    {
        return x >= 0 && x < width && y >= 0 && y < height;
    }

    public static readonly (int dx, int dy)[] Directions = new (int, int)[]
    {
        ( 1,  0),
        ( 0,  1),
        (-1,  0),
        ( 0, -1),
    };

    public List<SquareCoord> GetNeighbors()
    {
        var neighbors = new List<SquareCoord>(4);
        foreach (var (dx, dy) in Directions)
        {
            neighbors.Add(new SquareCoord(x + dx, y + dy));
        }
        return neighbors;
    }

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

public class MazeNode
{
    public MazeNode[] neighbors;
    public bool[] isConnected;
    public int x;
    public int y;

    public int sideCount;
    public bool isVisited;
    public int color = -1;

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

public class MazeData
{
    public MazeNode startNode;
    public MazeNode endNode;
    public int sideLength;
    public int sideCount;

    public MazeNode[,] nodes;

    public List<MazeNode> allNodes;

    public int totalNodes;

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