using System;
using System.Collections.Generic;
using System.Text;

namespace KuryeKargoUygulamasi
{
    internal class Dijkstra
    {
        public static double[] RouteCalculator(CsrGraph g, int source, int target, out int[] prev)
        {
            var dist = new double[g.NodeCount];
            prev = new int[g.NodeCount];
            Array.Fill(dist, double.PositiveInfinity);
            Array.Fill(prev, -1);

            var pq = new PriorityQueue<int, double>();
            dist[source] = 0;
            pq.Enqueue(source, 0);

            while (pq.TryDequeue(out int u, out double du))
            {
                if (du > dist[u]) continue;
                if (u == target) break;

                for (int k = g.Offsets[u]; k < g.Offsets[u + 1]; k++)
                {
                    int v = g.Targets[k];
                    double nd = du + g.Weights[k];
                    if (nd < dist[v])
                    {
                        dist[v] = nd;
                        prev[v] = u;
                        pq.Enqueue(v, nd);
                    }
                }
            }
            return dist;
        }
    }
}
