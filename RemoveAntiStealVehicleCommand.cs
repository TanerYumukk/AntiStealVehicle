using Rocket.API;
using Rocket.Unturned.Chat;
using System;
using System.Collections.Generic;
using System.Linq;

namespace AntiStealVehicle
{
    public class RemoveAntiStealVehicleCommand : IRocketCommand
    {
        public AllowedCaller AllowedCaller => AllowedCaller.Both;
        public string Name => "rsv";
        public string Help => "Removes a vehicle from the anti-steal protection list.";
        public string Syntax => "<VehicleID | VehicleName>";
        public List<string> Aliases => new List<string> { "removeantistealvehicle", "rasv" };
        public List<string> Permissions => new List<string> { "antisteal.manage" };

        public void Execute(IRocketPlayer caller, string[] command)
        {
            if (command.Length < 1)
            {
                UnturnedChat.Say(caller, Main.Instance.Translate("Cmd_Remove_Usage"), UnityEngine.Color.yellow);
                return;
            }

            string input = string.Join(" ", command).Trim();
            bool isNumber = ushort.TryParse(input, out ushort id);

            AntiVehicle targetVehicle = Main.AntiVehicles.Find(x =>
                (isNumber && x.VehicleId == id) ||
                (x.VehicleName != null && x.VehicleName.IndexOf(input, StringComparison.OrdinalIgnoreCase) >= 0)
            );

            if (targetVehicle == null)
            {
                UnturnedChat.Say(caller, Main.Instance.Translate("Cmd_Remove_NotFound", input), UnityEngine.Color.red);
                return;
            }

            Main.AntiVehicles.Remove(targetVehicle);
            Main.Instance.SaveAntiStealVehicles();
            UnturnedChat.Say(caller, Main.Instance.Translate("Cmd_Remove_Success", targetVehicle.VehicleName, targetVehicle.VehicleId), UnityEngine.Color.green);
        }
    }
}