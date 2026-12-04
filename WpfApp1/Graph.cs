namespace KuryeKargoUygulamasi
{
    public sealed class CsrGraph
    {
        public double[] Lat = null!;
        public double[] Lon = null!;
        public int[] Offsets = null!;
        public int[] Targets = null!;
        public float[] Weights = null!;

        public int NodeCount => Lat.Length;
        public int EdgeCount => Targets.Length;
    }
}