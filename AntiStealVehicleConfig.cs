using Rocket.API;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AntiStealVehicle
{
    public class AntiStealVehicleConfig : IRocketPluginConfiguration
    {
        public bool DebugMode;
        public bool GodModeEnabled; 
        public string WebhookUrl;
        public string ServerName;
        public string ServerIconUrl;
        public void LoadDefaults()
        {
            DebugMode = false;
            GodModeEnabled = true;
            WebhookUrl = "YOUR_WEBHOOK";
            ServerName = "Your Server Name";
            ServerIconUrl = "https://i.imgur.com/akanel.png";
        }
    }
}
