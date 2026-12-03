
using System;
using System.Collections.Generic;
using System.IO;
using OsmSharp;
using OsmSharp.Streams;

namespace KuryeKargoUygulamasi
{
    public class OsmGraphLoader
    {
        public RoadGraph LoadGraph(string filePath) //Zibilyon ram harci 140 mb -> 1.6 gb
        {
            var graph = new RoadGraph();
            var osmNodes = new Dictionary<long, Node>();
            var osmWays = new List<Way>();

            using var fileStream = File.OpenRead(filePath);
            var source = new PBFOsmStreamSource(fileStream);

            foreach (var osmGeo in source)
            {
                if (osmGeo is Node node && node.Id.HasValue && node.Latitude.HasValue && node.Longitude.HasValue)
                {
                    osmNodes[node.Id.Value] = node;
                }
                else if (osmGeo is Way way)
                {
                    osmWays.Add(way);
                }
            }

            foreach (var way in osmWays)
            {
                if (way.Nodes == null || way.Nodes.Length < 2)
                    continue;

                if (IsRestricted(way))
                    continue;

                string? oneway = way.Tags?.GetValue("oneway");
                string? junction = way.Tags?.GetValue("junction");

                bool reverse = oneway == "-1";
                bool isOneWay =
                    reverse ||
                    oneway == "yes" ||
                    oneway == "1" ||
                    oneway == "true" ||
                    junction == "roundabout";

                for (int i = 0; i < way.Nodes.Length - 1; i++)
                {
                    long firstId = way.Nodes[i];
                    long secondId = way.Nodes[i + 1];

                    if (!osmNodes.TryGetValue(firstId, out var firstNode) || !osmNodes.TryGetValue(secondId, out var secondNode))
                        continue;

                    var first = new RoadNode(
                        firstId,
                        firstNode.Latitude!.Value,
                        firstNode.Longitude!.Value);

                    var second = new RoadNode(
                        secondId,
                        secondNode.Latitude!.Value,
                        secondNode.Longitude!.Value);

                    graph.AddNode(first);
                    graph.AddNode(second);

                    double distance = CalculateDistance(first.Latitude, first.Longitude, second.Latitude, second.Longitude);

                    if (reverse)
                    {
                        graph.AddEdge(secondId, firstId, distance);
                    }
                    else if (isOneWay)
                    {
                        graph.AddEdge(firstId, secondId, distance);
                    }
                    else
                    {
                        graph.AddBidirectionalEdge(firstId, secondId, distance);
                    }
                }
            }


            Console.WriteLine($"Node sayısı: {graph.Nodes.Count}");
            int edgeCount = graph.AdjacencyList.Values.Sum(x => x.Count);
            Console.WriteLine($"Bağlantı sayısı: {edgeCount}");

            return graph;
        }

        private bool IsRestricted(Way way)
        {
            string? access = way.Tags?.GetValue("access");
            string? vehicle = way.Tags?.GetValue("vehicle");
            string? motorVehicle = way.Tags?.GetValue("motor_vehicle");
            string? motorcar = way.Tags?.GetValue("motorcar");

            return IsBlocked(access) ||
                   IsBlocked(vehicle) ||
                   IsBlocked(motorVehicle) ||
                   IsBlocked(motorcar);
        }

        private bool IsBlocked(string? value)
        {
            return value == "no" || value == "private";
        }

        private double CalculateDistance(double lat1, double lon1, double lat2, double lon2) // Haversine Formülü
        {
            const double earthRadius = 6371000;

            double dLat = (lat2 - lat1) * Math.PI / 180;
            double dLon = (lon2 - lon1) * Math.PI / 180;

            double a =
                Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(lat1 * Math.PI / 180) *
                Math.Cos(lat2 * Math.PI / 180) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

            double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

            return earthRadius * c;
        }
    }
}
