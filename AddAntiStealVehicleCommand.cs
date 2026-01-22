using Rocket.API;
using Rocket.Unturned.Chat;
using SDG.Unturned;
using System;
using System.Collections.Generic;

namespace AntiStealVehicle
{
    public class AddAntiStealVehicleCommand : IRocketCommand
    {
        public AllowedCaller AllowedCaller => AllowedCaller.Both;
        public string Name => "asv";
        public string Help => "Adds a vehicle to the anti-steal protection list.";
        public string Syntax => "<VehicleID | VehicleName>";
        public List<string> Aliases => new List<string> { "antistealvehicle", "addantistealvehicle", "aasv" };
        public List<string> Permissions => new List<string> { "antisteal.manage" };

        public void Execute(IRocketPlayer caller, string[] command)
        {
            if (command.Length < 1)
            {
                UnturnedChat.Say(caller, Main.Instance.Translate("Cmd_Usage"), UnityEngine.Color.yellow);
                return;
            }

            string input = string.Join(" ", command).Trim();
            ushort foundId = 0;
            string foundName = "";
            bool isFound = false;
            bool isNumber = ushort.TryParse(input, out ushort id);

            List<Asset> allAssets = new List<Asset>();
            Assets.find(allAssets);

            foreach (var asset in allAssets)
            {
                if (asset is VehicleAsset v)
                {
                    if ((isNumber && v.id == id) || (v.vehicleName != null && v.vehicleName.IndexOf(input, StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        foundId = v.id;
                        foundName = v.vehicleName;
                        isFound = true;
                        break;
                    }
                }
                else if (asset is VehicleRedirectorAsset vr)
                {
                    if ((isNumber && vr.id == id) || (vr.name != null && vr.name.IndexOf(input, StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        foundId = vr.id;
                        foundName = vr.name;
                        isFound = true;
                        break;
                    }
                }
            }

            if (!isFound)
            {
                UnturnedChat.Say(caller, Main.Instance.Translate("Cmd_NotFound", input), UnityEngine.Color.red);
                return;
            }

            if (Main.AntiVehicles.Exists(x => x.VehicleId == foundId))
            {
                UnturnedChat.Say(caller, Main.Instance.Translate("Cmd_AlreadyExists", foundName, foundId), UnityEngine.Color.yellow);
                return;
            }
            Main.AntiVehicles.Add(new AntiVehicle(foundId, foundName));
            Main.Instance.SaveAntiStealVehicles();
            UnturnedChat.Say(caller, Main.Instance.Translate("Cmd_Success", foundName, foundId), UnityEngine.Color.green);
        }
    }
}