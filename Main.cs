using Newtonsoft.Json;
using Rocket.API;
using Rocket.API.Collections;
using Rocket.Core.Logging;
using Rocket.Core.Plugins;
using Rocket.Unturned.Chat;
using Rocket.Unturned.Player;
using SDG.Unturned;
using Steamworks;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Threading.Tasks;
using UnityEngine;
using Logger = Rocket.Core.Logging.Logger;

namespace AntiStealVehicle
{
    public class Main : RocketPlugin<AntiStealVehicleConfig>
    {
        public static Main Instance { get; private set; }
        private string AntiVehicleJsonFilePath => Path.Combine(Directory, "AntiVehicles.json");
        public static List<AntiVehicle> AntiVehicles = new List<AntiVehicle>();

        protected override void Load()
        {
            Instance = this;
            VehicleManager.onVehicleLockpicked += OnVehicleLockpicked;
            VehicleManager.onDamageVehicleRequested += OnDamageVehicleRequested;
            LoadAntiStealVehicles();

            Logger.Log("AntiStealVehicle Loaded!");
            System.Console.ForegroundColor = ConsoleColor.Cyan;
            Logger.Log($" > Developer    : Nel Plugins (Akanel)");
            Logger.Log($" > Discord      : https://discord.gg/tBtCgJpCvq");
            Logger.Log("-------------------------------------------------------------------");

            string countStatus = $"{AntiVehicles.Count} Vehicles";
            string godModeStatus = Configuration.Instance.GodModeEnabled ? "Active [ON]" : "Disabled [OFF]";
            string debugStatus = Configuration.Instance.DebugMode ? "Enabled" : "Disabled";

            Logger.LogWarning($" [STATS] Protected List : {countStatus}");
            Logger.LogWarning($" [SYS]   GodMode        : {godModeStatus}");
            Logger.LogWarning($" [SYS]   Debug Mode     : {debugStatus}");

            System.Console.ForegroundColor = ConsoleColor.Red;
            Logger.Log("===================================================================");
            System.Console.ResetColor();
        }

        protected override void Unload()
        {
            VehicleManager.onVehicleLockpicked -= OnVehicleLockpicked;
            VehicleManager.onDamageVehicleRequested -= OnDamageVehicleRequested;
            SaveAntiStealVehicles();
            Instance = null;
        }
        private void OnDamageVehicleRequested(CSteamID instigatorSteamID, InteractableVehicle vehicle, ref ushort pendingTotalDamage, ref bool canRepair, ref bool shouldAllow, EDamageOrigin damageOrigin)
        {
            if (!Configuration.Instance.GodModeEnabled) return;
            var protectedVehicle = AntiVehicles.Find(x => x.VehicleId == vehicle.asset.id || x.VehicleId == vehicle.skinID);

            if (protectedVehicle != null)
            {
                shouldAllow = false;
                pendingTotalDamage = 0;
                canRepair = false;

                if (Configuration.Instance.DebugMode)
                {
                    if (damageOrigin != EDamageOrigin.Vehicle_Collision_Self_Damage)
                    {
                        Logger.Log($"[AntiSteal-GodMode] {vehicle.asset.vehicleName} prevented from taking damage! (Type: {damageOrigin})");
                    }
                }
            }
        }
        private void OnVehicleLockpicked(InteractableVehicle vehicle, Player player, ref bool allow)
        {
            var protectedVehicle = AntiVehicles.Find(x => x.VehicleId == vehicle.asset.id || x.VehicleId == vehicle.skinID);

            if (protectedVehicle == null) return;

            if (Configuration.Instance.DebugMode)
            {
                Logger.LogWarning($"[AntiSteal] Blocked Vehicle: {vehicle.asset.vehicleName} (ID: {vehicle.asset.id})");
            }

            UnturnedPlayer uPlayer = UnturnedPlayer.FromPlayer(player);
            bool hasBypass = uPlayer.HasPermission("nel.stealbypass");

            if (hasBypass)
            {
                allow = true;
                UnturnedChat.Say(uPlayer, Translate("Bypass_Msg"), Color.yellow);
                SendDetailedWebhook(uPlayer, vehicle, true, Configuration.Instance.WebhookUrl, true);
            }
            else
            {
                allow = false;
                UnturnedChat.Say(uPlayer, Translate("Blocked_Msg"), Color.red);
                SendDetailedWebhook(uPlayer, vehicle, false, Configuration.Instance.WebhookUrl, false);
            }
        }

        public void LoadAntiStealVehicles()
        {
            if (File.Exists(AntiVehicleJsonFilePath))
            {
                try
                {
                    string jsonData = File.ReadAllText(AntiVehicleJsonFilePath);
                    AntiVehicles = JsonConvert.DeserializeObject<List<AntiVehicle>>(jsonData) ?? new List<AntiVehicle>();
                }
                catch
                {
                    AntiVehicles = new List<AntiVehicle>();
                }
            }
            else
            {
                AntiVehicles = new List<AntiVehicle>();
                SaveAntiStealVehicles();
            }
        }

        public void SaveAntiStealVehicles()
        {
            try
            {
                File.WriteAllText(AntiVehicleJsonFilePath, JsonConvert.SerializeObject(AntiVehicles, Formatting.Indented));
            }
            catch { }
        }

        public void SendDetailedWebhook(UnturnedPlayer player, InteractableVehicle vehicle, bool isSuccess, string webhookUrl, bool isBypass)
        {
            if (string.IsNullOrEmpty(webhookUrl) || webhookUrl.Contains("YOUR_WEBHOOK")) return;

            Task.Run(() =>
            {
                try
                {
                    using (WebClient client = new WebClient())
                    {
                        client.Headers.Add("Content-Type", "application/json");

                        var pos = player.Position;
                        string location = $"X: {Math.Round(pos.x, 0)}, Y: {Math.Round(pos.y, 0)}, Z: {Math.Round(pos.z, 0)}";

                        string title = isSuccess ? Translate("Webhook_Title_Bypass") : Translate("Webhook_Title_Blocked");
                        int color = isSuccess ? 16776960 : 15158332;

                        string displayVehicleName = vehicle.asset.vehicleName;
                        if (vehicle.skinID != 0 && vehicle.skinID != vehicle.asset.id)
                        {
                            displayVehicleName += $" (Skin ID: {vehicle.skinID})";
                        }

                        string statusText = isBypass ? Translate("Webhook_Status_Bypass") : Translate("Webhook_Status_Blocked");
                        string description = Translate("Webhook_Desc", player.DisplayName);

                        var embedPayload = new
                        {
                            username = Configuration.Instance.ServerName + " Security",
                            avatar_url = Configuration.Instance.ServerIconUrl,
                            embeds = new[]
                            {
                                new
                                {
                                    title = title,
                                    description = description,
                                    color = color,
                                    fields = new[]
                                    {
                                        new { name = Translate("Webhook_Player"), value = $"**{player.DisplayName}**\n[{player.CSteamID}](https://steamcommunity.com/profiles/{player.CSteamID})", inline = true },
                                        new { name = Translate("Webhook_Vehicle"), value = $"**{displayVehicleName}**", inline = true },
                                        new { name = Translate("Webhook_Location"), value = $"`{location}`", inline = false },
                                        new { name = Translate("Webhook_Status"), value = statusText, inline = true },
                                        new { name = "━━━━━━━━━━━━━━━━━━━━━━━━", value = "🛠️ Developer: **[Nel Plugins (Akanel)](https://discord.gg/tBtCgJpCvq)**", inline = false }

                                    },
                                    footer = new { text = DateTime.Now.ToString("HH:mm:ss") }
                                }
                            }
                        };

                        client.UploadString(webhookUrl, "POST", JsonConvert.SerializeObject(embedPayload));
                    }
                }
                catch { }
            });
        }
        public override TranslationList DefaultTranslations => new TranslationList
        {
            { "Bypass_Msg", "You have opened a restricted vehicle using bypass permission." },
            { "Blocked_Msg", "Stealing this vehicle is prohibited! (Special Vehicle)" },
            { "Webhook_Title_Bypass", "⚠️ Protected Vehicle Stolen (Bypass)" },
            { "Webhook_Title_Blocked", "🚨 Vehicle Theft Attempt Blocked" },
            { "Webhook_Desc", "**{0}** interfered with a restricted vehicle." },
            { "Webhook_Player", "👤 Player" },
            { "Webhook_Vehicle", "🚗 Vehicle" },
            { "Webhook_Location", "📍 Location" },
            { "Webhook_Status", "🛠️ Status" },
            { "Webhook_Status_Bypass", "Bypass Used" },
            { "Webhook_Status_Blocked", "Blocked" },
            // --- COMMAND TRANSLATIONS ---
            { "Cmd_Usage", "Usage: /asv <VehicleID or Name>" },
            { "Cmd_NotFound", "'{0}' not found!" },
            { "Cmd_AlreadyExists", "{0} (ID: {1}) is already in the protection list!" },
            { "Cmd_Success", "{0} (ID: {1}) successfully blocked." },
            { "Cmd_Remove_Usage", "Usage: /rsv <VehicleID or Name>" },
            { "Cmd_Remove_NotFound", "Vehicle '{0}' is not in the protection list." },
            { "Cmd_Remove_Success", "{0} (ID: {1}) removed from protection." },
        };
    }
}