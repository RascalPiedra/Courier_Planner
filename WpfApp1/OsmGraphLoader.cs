using OsmSharp;
using OsmSharp.Streams;
using System.IO;

namespace KuryeKargoUygulamasi
{
    public class OsmGraphLoader
    {
        private static readonly HashSet<string> AllowedHighways = new()
        {
            "motorway", "motorway_link", "trunk", "trunk_link",
            "primary", "primary_link", "secondary", "secondary_link",
            "tertiary", "tertiary_link", "unclassified", "residential",
            "living_street", "service"
        };

        private readonly struct WayData
        {
            public readonly long[] Nodes;
            public readonly sbyte Dir; 
            public WayData(long[] nodes, sbyte dir) { Nodes = nodes; Dir = dir; }
        }

        public CsrGraph LoadGraph(string filePath)
        {
            var idToIndex = new Dictionary<long, int>();
            var ways = new List<WayData>();

            
            using (var fs = File.OpenRead(filePath))
            {
                foreach (var geo in new PBFOsmStreamSource(fs))
                {
                    if (geo is not Way way || way.Nodes == null || way.Nodes.Length < 2)
                        continue;

                    string? hw = way.Tags?.GetValue("highway");
                    if (hw == null || !AllowedHighways.Contains(hw))
                        continue;

                    if (IsRestricted(way))
                        continue;

                    string? oneway = way.Tags?.GetValue("oneway");
                    string? junction = way.Tags?.GetValue("junction");

                    sbyte dir = 0;
                    if (oneway == "-1") dir = -1;
                    else if (oneway == "yes" || oneway == "1" || oneway == "true" || junction == "roundabout")
                        dir = 1;

                    foreach (long id in way.Nodes)
                    {
                        if (!idToIndex.ContainsKey(id))
                        {
                            int next = idToIndex.Count;
                            idToIndex[id] = next;
                        }
                    }

                    ways.Add(new WayData(way.Nodes, dir));
                }
            }

            int n = idToIndex.Count;
            var lat = new double[n];
            var lon = new double[n];
            Array.Fill(lat, double.NaN);
            Array.Fill(lon, double.NaN);

            
            using (var fs = File.OpenRead(filePath))
            {
                foreach (var geo in new PBFOsmStreamSource(fs))
                {
                    if (geo is Node node)
                    {
                        if (node.Id.HasValue && node.Latitude.HasValue && node.Longitude.HasValue && idToIndex.TryGetValue(node.Id.Value, out int idx))
                        {
                            lat[idx] = node.Latitude.Value;
                            lon[idx] = node.Longitude.Value;
                        }
                    }
                    else if (geo is Way)
                    {
                        break;
                    }
                }
            }

            // Kenarları say -> offsets
            var offsets = new int[n + 1];
            ForEachEdge(ways, idToIndex, lat, lon, (a, b, w) => offsets[a + 1]++);
            for (int i = 0; i < n; i++) offsets[i + 1] += offsets[i];

            // Kenarları yerleştir
            int m = offsets[n];
            var targets = new int[m];
            var weights = new float[m];
            var pos = new int[n];
            Array.Copy(offsets, pos, n);

            ForEachEdge(ways, idToIndex, lat, lon, (a, b, w) =>
            {
                int p = pos[a]++;
                targets[p] = b;
                weights[p] = w;
            });

            Console.WriteLine($"Node sayısı: {n}");
            Console.WriteLine($"Bağlantı sayısı: {m}");

            return new CsrGraph { Lat = lat, Lon = lon, Offsets = offsets, Targets = targets, Weights = weights };
        }

        private static void ForEachEdge(
            List<WayData> ways, Dictionary<long, int> idToIndex,
            double[] lat, double[] lon, Action<int, int, float> add)
        {
            foreach (var way in ways)
            {
                var nodes = way.Nodes;
                for (int i = 0; i < nodes.Length - 1; i++)
                {
                    int a = idToIndex[nodes[i]];
                    int b = idToIndex[nodes[i + 1]];

                    if (double.IsNaN(lat[a]) || double.IsNaN(lat[b]))
                        continue; // koordinatı dosyada olmayan node

                    float d = (float)Haversine(lat[a], lon[a], lat[b], lon[b]);
                    if (d <= 0) continue;

                    if (way.Dir == 1) add(a, b, d);
                    else if (way.Dir == -1) add(b, a, d);
                    else { add(a, b, d); add(b, a, d); }
                }
            }
        }

        private static bool IsRestricted(Way way)
        {
            return IsBlocked(way.Tags?.GetValue("access")) ||
                   IsBlocked(way.Tags?.GetValue("vehicle")) ||
                   IsBlocked(way.Tags?.GetValue("motor_vehicle")) ||
                   IsBlocked(way.Tags?.GetValue("motorcar"));
        }

        private static bool IsBlocked(string? v) => v == "no" || v == "private";

        private static double Haversine(double lat1, double lon1, double lat2, double lon2)
        {
            const double R = 6371000;
            double dLat = (lat2 - lat1) * Math.PI / 180;
            double dLon = (lon2 - lon1) * Math.PI / 180;
            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                       Math.Cos(lat1 * Math.PI / 180) * Math.Cos(lat2 * Math.PI / 180) *
                       Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            return R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        }
    }
}