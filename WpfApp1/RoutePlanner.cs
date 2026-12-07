namespace KuryeKargoUygulamasi
{
    public sealed class RouteResult
    {
        public List<(double Lat, double Lon)> Points { get; } = new();
        public List<string> Steps { get; } = new();
        public double TotalMeters { get; set; }
    }

    public sealed class RoutePlanner
    {
        private readonly CsrGraph g;

        public RoutePlanner(CsrGraph g)
        {
            this.g = g;
        }

        private int FindNearestNode(double lat, double lon)
        {
            double cosLat = Math.Cos(lat * Math.PI / 180);
            int best = -1;
            double bestD = double.MaxValue;

            for (int i = 0; i < g.NodeCount; i++)
            {
                if (double.IsNaN(g.Lat[i])) continue;

                double dy = g.Lat[i] - lat;
                double dx = (g.Lon[i] - lon) * cosLat;
                double d = dx * dx + dy * dy;

                if (d < bestD) { bestD = d; best = i; }
            }

            return best;
        }

        public RouteResult? Plan(double startLat, double startLon, IReadOnlyList<Package> packages)
        {
            int k = packages.Count;
            if (k == 0) return null;

            int cur = FindNearestNode(startLat, startLon);
            var pickupNode = new int[k];
            var deliveryNode = new int[k];

            for (int i = 0; i < k; i++)
            {
                pickupNode[i] = FindNearestNode(packages[i].PickupLatitude, packages[i].PickupLongitude);
                deliveryNode[i] = FindNearestNode(packages[i].DestinationLatitude, packages[i].DestinationLongitude);
            }

            if (cur < 0 || pickupNode.Any(x => x < 0) || deliveryNode.Any(x => x < 0))
                return null;

            var pickedUp = new bool[k];
            var delivered = new bool[k];

            var result = new RouteResult();
            result.Points.Add((g.Lat[cur], g.Lon[cur]));

            for (int step = 0; step < 2 * k; step++)
            {
                var candidates = new List<(int Index, bool IsPickup, int Node)>();

                for (int i = 0; i < k; i++)
                {
                    if (!pickedUp[i]) candidates.Add((i, true, pickupNode[i]));
                    else if (!delivered[i]) candidates.Add((i, false, deliveryNode[i]));
                }

                double[] dist = Dijkstra.RouteCalculator(g, cur, candidates.Select(c => c.Node).ToArray(), out int[] prev);

                int bestIdx = -1;
                double bestD = double.PositiveInfinity;
                for (int j = 0; j < candidates.Count; j++)
                {
                    double d = dist[candidates[j].Node];
                    if (d < bestD) { bestD = d; bestIdx = j; }
                }

                if (bestIdx == -1) return null;

                var chosen = candidates[bestIdx];

                var stack = new Stack<int>();
                for (int v = chosen.Node; v != cur; v = prev[v])
                    stack.Push(v);

                while (stack.Count > 0)
                {
                    int v = stack.Pop();
                    result.Points.Add((g.Lat[v], g.Lon[v]));
                }

                result.TotalMeters += bestD;
                result.Steps.Add($"Paket {packages[chosen.Index].Id} {(chosen.IsPickup ? "alış" : "teslim")}");

                if (chosen.IsPickup) pickedUp[chosen.Index] = true;
                else delivered[chosen.Index] = true;

                cur = chosen.Node;
            }

            return result;
        }
    }
}