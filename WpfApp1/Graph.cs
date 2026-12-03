
namespace Kurye_Kargo_Uygulaması
{
    public class RoadNode
    {
        public long Id { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }

        public RoadNode(long id, double latitude, double longitude)
        {
            Id = id;
            Latitude = latitude;
            Longitude = longitude;
        }
    }

    public class RoadEdge
    {
        public long FromNodeId { get; set; }
        public long ToNodeId { get; set; }
        public double Distance { get; set; }

        public RoadEdge(long fromNodeId, long toNodeId, double distance)
        {
            FromNodeId = fromNodeId;
            ToNodeId = toNodeId;
            Distance = distance;
        }
    }

    public class RoadGraph
    {
        public Dictionary<long, RoadNode> Nodes { get; private set; }
        public Dictionary<long, List<RoadEdge>> AdjacencyList { get; private set; }

        public RoadGraph()
        {
            Nodes = new Dictionary<long, RoadNode>();
            AdjacencyList = new Dictionary<long, List<RoadEdge>>();
        }

        public void AddNode(RoadNode node)
        {
            if (Nodes.ContainsKey(node.Id))
                return;

            Nodes.Add(node.Id, node);
            AdjacencyList.Add(node.Id, new List<RoadEdge>());
        }

        public void AddEdge(long fromNodeId, long toNodeId, double distance)
        {
            if (!Nodes.ContainsKey(fromNodeId) || !Nodes.ContainsKey(toNodeId))
                throw new ArgumentException("Bağlantı yapılacak düğümler graf içerisinde bulunmalıdır.");

            if (distance <= 0)
                throw new ArgumentException("Yol mesafesi sıfırdan büyük olmalıdır.");

            AdjacencyList[fromNodeId].Add(new RoadEdge(fromNodeId, toNodeId, distance));
        }

        public void AddBidirectionalEdge(long node1Id, long node2Id, double distance)
        {
            AddEdge(node1Id, node2Id, distance);
            AddEdge(node2Id, node1Id, distance);
        }
    }
}
