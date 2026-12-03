using System;
using System.Collections.Generic;
using System.Text;


namespace KuryeKargoUygulamasi
{
    public class Package
    {
        public int Id { get; set; }

        public required string PickupAddress { get; set; }

        public required string DestinationAddress { get; set; }

        public double PickupLatitude { get; set; }

        public double PickupLongitude { get; set; }

        public double DestinationLatitude { get; set; }

        public double DestinationLongitude { get; set; }
    }
}

