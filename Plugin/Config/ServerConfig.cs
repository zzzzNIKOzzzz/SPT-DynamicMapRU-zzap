using System;
using System.Text.Json;
using System.Threading.Tasks;
using EFT.Communications;
using SPTushonka.Common.Http;

namespace DynamicMaps.Config
{
    public sealed class ServerConfig
    {
        public bool AllowShowFriendlyPlayerMarkersInRaid { get; set; }
        public bool AllowShowEnemyPlayerMarkersInRaid { get; set; }
        public bool AllowShowBossMarkersInRaid { get; set; }
        public bool AllowShowScavMarkersInRaid { get; set; }

        public static ServerConfig Current { get; private set; } = new();

        internal static async Task LoadAsync()
        {
            try
            {
                var payload = await RequestHandler.GetJsonAsync("/dynamicmaps/load");
                Current = JsonSerializer.Deserialize<ServerConfig>(payload, JsonSerializerOptions.Web) ?? new();
                Plugin.Log.LogInfo("Конфигурация сервера загружена");
                Plugin.Instance.Map?.ReadConfig();
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"Не удалось загрузить конфигурацию сервера: {e}");
                NotificationManager.DisplayWarningNotification("Не удалось загрузить конфигурацию сервера Dynamic Maps — проверьте сервер");
            }
        }
    }
}
