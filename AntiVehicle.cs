using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace AntiStealVehicle
{

    public class AntiVehicle
    {
        public ushort VehicleId { get; set; }
        public string VehicleName { get; set; }

        public AntiVehicle(ushort id, string name)
        {
            VehicleId = id;
            VehicleName = name;
        }
    }
}
