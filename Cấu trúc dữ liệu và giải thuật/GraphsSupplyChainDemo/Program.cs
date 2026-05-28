using System;
using System.Collections.Generic;
using System.Linq;

namespace GraphsSupplyChainDemo;

internal static class Program
{
    private static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        var nodeNames = new[]
        {
            "Supplier",
            "PortA",
            "WarehouseNorth",
            "WarehouseSouth",
            "RetailHanoi",
            "RetailDanang",
            "RetailSaigon",
            "Sink"
        };

        var idOf = nodeNames
            .Select((name, id) => new { name, id })
            .ToDictionary(x => x.name, x => x.id);

        var network = new FlowNetwork(nodeNames.Length);

        AddRoute(network, idOf, "Supplier", "PortA", capacity: 120, unitCost: 1);
        AddRoute(network, idOf, "Supplier", "WarehouseNorth", capacity: 80, unitCost: 2);
        AddRoute(network, idOf, "Supplier", "WarehouseSouth", capacity: 100, unitCost: 2);

        AddRoute(network, idOf, "PortA", "WarehouseNorth", capacity: 90, unitCost: 1);
        AddRoute(network, idOf, "PortA", "WarehouseSouth", capacity: 70, unitCost: 2);

        AddRoute(network, idOf, "WarehouseNorth", "RetailHanoi", capacity: 70, unitCost: 2);
        AddRoute(network, idOf, "WarehouseNorth", "RetailDanang", capacity: 40, unitCost: 3);
        AddRoute(network, idOf, "WarehouseSouth", "RetailDanang", capacity: 50, unitCost: 2);
        AddRoute(network, idOf, "WarehouseSouth", "RetailSaigon", capacity: 80, unitCost: 2);

        var demand = new Dictionary<string, int>
        {
            ["RetailHanoi"] = 40,
            ["RetailDanang"] = 35,
            ["RetailSaigon"] = 45
        };

        foreach (var (retail, qty) in demand)
        {
            AddRoute(network, idOf, retail, "Sink", capacity: qty, unitCost: 0);
        }

        var source = idOf["Supplier"];
        var sink = idOf["Sink"];
        var totalDemand = demand.Values.Sum();

        var (maxFlow, minCost, shippedEdges) = network.MinCostMaxFlow(source, sink, totalDemand);

        Console.WriteLine("=== Graphs & Supply Chain Optimization Demo (C#) ===");
        Console.WriteLine();
        Console.WriteLine("Bài toán: phân phối hàng từ Supplier đến các Retail node qua nhiều tuyến vận chuyển.");
        Console.WriteLine("Mục tiêu: thỏa demand với tổng chi phí vận chuyển nhỏ nhất.");
        Console.WriteLine();
        Console.WriteLine($"Tổng demand: {totalDemand} units/day");
        Console.WriteLine($"Đã giao:     {maxFlow} units/day");
        Console.WriteLine($"Tổng chi phí tối ưu: {minCost}");
        Console.WriteLine();

        if (maxFlow < totalDemand)
        {
            Console.WriteLine("Cảnh báo: mạng lưới không đủ capacity để đáp ứng toàn bộ demand.");
            Console.WriteLine();
        }

        Console.WriteLine("Chi tiết luồng tối ưu trên từng cạnh:");
        foreach (var edge in shippedEdges.OrderBy(e => e.From).ThenBy(e => e.To))
        {
            Console.WriteLine(
                $"- {nodeNames[edge.From],-16} -> {nodeNames[edge.To],-16} | flow={edge.Flow,3} | unitCost={edge.UnitCost,2} | edgeCost={edge.Flow * edge.UnitCost,4}");
        }

        Console.WriteLine();
        Console.WriteLine("Chi phí trung bình mỗi unit:");
        var avgCost = maxFlow == 0 ? 0 : (double)minCost / maxFlow;
        Console.WriteLine($"- {avgCost:F2} cost/unit");
    }

    private static void AddRoute(FlowNetwork network, IReadOnlyDictionary<string, int> idOf, string from, string to, int capacity, int unitCost)
    {
        network.AddEdge(idOf[from], idOf[to], capacity, unitCost);
    }
}

internal sealed class FlowNetwork
{
    private readonly List<Edge>[] _graph;

    public FlowNetwork(int nodeCount)
    {
        _graph = new List<Edge>[nodeCount];
        for (var i = 0; i < nodeCount; i++)
        {
            _graph[i] = new List<Edge>();
        }
    }

    public void AddEdge(int from, int to, int capacity, int unitCost)
    {
        var forward = new Edge(from, to, capacity, unitCost);
        var backward = new Edge(to, from, 0, -unitCost);

        forward.Reverse = backward;
        backward.Reverse = forward;

        _graph[from].Add(forward);
        _graph[to].Add(backward);
    }

    public (int maxFlow, int minCost, IReadOnlyList<Shipment> shippedEdges) MinCostMaxFlow(int source, int sink, int maxRequiredFlow)
    {
        var nodeCount = _graph.Length;
        var potential = new int[nodeCount];
        var flow = 0;
        var cost = 0;

        while (flow < maxRequiredFlow)
        {
            var dist = Enumerable.Repeat(int.MaxValue / 4, nodeCount).ToArray();
            var parent = new Edge?[nodeCount];
            var inQueue = new bool[nodeCount];
            var queue = new PriorityQueue<int, int>();

            dist[source] = 0;
            queue.Enqueue(source, 0);

            while (queue.Count > 0)
            {
                var u = queue.Dequeue();
                if (inQueue[u])
                {
                    continue;
                }

                inQueue[u] = true;

                foreach (var edge in _graph[u])
                {
                    if (edge.RemainingCapacity <= 0)
                    {
                        continue;
                    }

                    var v = edge.To;
                    var reducedCost = edge.UnitCost + potential[u] - potential[v];
                    var candidate = dist[u] + reducedCost;

                    if (candidate >= dist[v])
                    {
                        continue;
                    }

                    dist[v] = candidate;
                    parent[v] = edge;
                    queue.Enqueue(v, candidate);
                    inQueue[v] = false;
                }
            }

            if (parent[sink] is null)
            {
                break;
            }

            for (var i = 0; i < nodeCount; i++)
            {
                if (dist[i] < int.MaxValue / 4)
                {
                    potential[i] += dist[i];
                }
            }

            var addFlow = maxRequiredFlow - flow;
            for (var v = sink; v != source; v = parent[v]!.From)
            {
                addFlow = Math.Min(addFlow, parent[v]!.RemainingCapacity);
            }

            for (var v = sink; v != source; v = parent[v]!.From)
            {
                parent[v]!.Push(addFlow);
                cost += addFlow * parent[v]!.UnitCost;
            }

            flow += addFlow;
        }

        var shipments = _graph
            .SelectMany(edges => edges)
            .Where(e => e.Capacity > 0 && e.Flow > 0)
            .Select(e => new Shipment(e.From, e.To, e.Flow, e.UnitCost))
            .ToList();

        return (flow, cost, shipments);
    }
}

internal sealed class Edge
{
    public Edge(int from, int to, int capacity, int unitCost)
    {
        From = from;
        To = to;
        Capacity = capacity;
        UnitCost = unitCost;
    }

    public int From { get; }
    public int To { get; }
    public int Capacity { get; }
    public int UnitCost { get; }
    public int Flow { get; private set; }
    public int RemainingCapacity => Capacity - Flow;
    public Edge Reverse { get; set; } = null!;

    public void Push(int amount)
    {
        Flow += amount;
        Reverse.Flow -= amount;
    }
}

internal readonly record struct Shipment(int From, int To, int Flow, int UnitCost);
