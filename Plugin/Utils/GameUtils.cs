using System;
using System.Collections.Generic;
using System.Linq;
using Comfort.Common;
using DynamicMaps.Config;
using EFT;
using EFT.InventoryLogic;
using EFT.Vehicle;
using SPTushonka.Reflection.Utils;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace DynamicMaps.Utils
{
    public static class GameUtils
    {
        public static Profile PlayerProfile => PatchConstants.BackEndSession.Profile;

        private static HashSet<WildSpawnType> _trackedBosses = new HashSet<WildSpawnType>
        {
            WildSpawnType.bossBoar,             // Kaban
            WildSpawnType.bossBully,            // Reshala
            WildSpawnType.bossGluhar,           // Glukhar
            WildSpawnType.bossKilla,
            WildSpawnType.bossKnight,
            WildSpawnType.followerBigPipe,
            WildSpawnType.followerBirdEye,
            WildSpawnType.bossKolontay,
            WildSpawnType.bossKojaniy,          // Shturman
            WildSpawnType.bossSanitar,
            WildSpawnType.bossTagilla,
            WildSpawnType.bossPartisan,
            WildSpawnType.bossZryachiy,
            WildSpawnType.gifter,               // Santa
            WildSpawnType.arenaFighterEvent,    // Blood Hounds
            WildSpawnType.sectantPriest,        // Cultist Priest
            WildSpawnType.bossTagillaAgro,      // Tagilla Labyrinth
            WildSpawnType.bossKillaAgro,        // Killa Labyrinth
            WildSpawnType.tagillaHelperAgro,    // Tagilla Helper Labyrinth
            WildSpawnType.bossWedge,
            WildSpawnType.bossWedgeLab,
            WildSpawnType.bossBullyBlackDiv,    // Reshala with Black Division guards
            WildSpawnType.bossScourgeEventLab,
            (WildSpawnType) 199,                // Legion
            (WildSpawnType) 801,                // Punisher
        };

        private static readonly Dictionary<string, string> MapLookUp = new()
        {
            { "factory4_day", "574eb85c245977648157eec3" },
            { "factory4_night", "574eb85c245977648157eec3" },
            { "Woods", "5900b89686f7744e704a8747" },
            { "bigmap", "5798a2832459774b53341029" },
            { "Interchange", "5be4038986f774527d3fae60" },
            { "RezervBase", "6738034a9713b5f42b4a8b78" },
            { "Shoreline", "5a8036fb86f77407252ddc02" },
            { "laboratory", "6738034e9d22459ad7cd1b81" },
            { "Lighthouse", "6738035350b24a4ae4a57997" },
            { "TarkovStreets", "673803448cb3819668d77b1b" },
            { "Sandbox", "6738033eb7305d3bdafe9518"},
            { "Sandbox_high", "6738033eb7305d3bdafe9518"},
            { "Labyrinth", "68f1ad32317cc52f4c0b6fae" },
            { "Sandbox_start", "6738033eb7305d3bdafe9518" },
            { "laboratory_dark", "6738034e9d22459ad7cd1b81" },
        };
        private static string _warnedLocation;
        
        public static bool IsInRaid()
        {
            var game = Singleton<AbstractGame>.Instance;
            var botGame = Singleton<IBotGame>.Instance;

            return ((game != null) && game.InRaid)
                || ((botGame != null) && botGame.Status != GameStatus.Stopped
                                      && botGame.Status != GameStatus.Stopping
                                      && botGame.Status != GameStatus.SoftStopping);
        }

        public static string GetCurrentMapInternalName()
        {
            var gameWorld = Singleton<GameWorld>.Instance;
            return gameWorld?.MainPlayer?.Location;
        }
        
        public static Player GetMainPlayer()
        {
            var gameWorld = Singleton<GameWorld>.Instance;
            return gameWorld?.MainPlayer;
        }

        public static Profile GetPlayerProfile()
        {
            return PlayerProfile;
        }

        public static BTRView GetBTRView()
        {
            var gameWorld = Singleton<GameWorld>.Instance;
            return gameWorld?.BtrController?.BtrView;
        }

        public static bool IsScavRaid()
        {
            var player = GetMainPlayer();
            return IsInRaid() && (player != null) && player.Side == EPlayerSide.Savage;
        }

        public static string BSGLocalized(this MongoID id)
        {
            return id?.ToString().BSGLocalized() ?? "";
        }
        
        public static string BSGLocalized(this string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return "";
            }

            return id.Localized();
        }

        public static bool IsGroupedWithMainPlayer(this IPlayer player)
        {
            var mainPlayerGroupId = GetMainPlayer().GroupId;
            return !string.IsNullOrEmpty(mainPlayerGroupId) && player.GroupId == mainPlayerGroupId;
        }

        public static bool IsTrackedBoss(this IPlayer player)
        {
            return player.Profile.Side == EPlayerSide.Savage && _trackedBosses.Contains(player.Profile.Info.Settings.Role);
        }

        public static bool IsPMC(this IPlayer player)
        {
            return player.Profile.Side == EPlayerSide.Bear || player.Profile.Side == EPlayerSide.Usec;
        }

        public static bool IsScav(this IPlayer player)
        {
            return player.Profile.Side == EPlayerSide.Savage;
        }

        // zzap: factions that sit on the Savage side but are not plain scavs
        public enum BotFaction
        {
            None,
            BossFollower,
            Raider,
            Rogue,
            Cultist,
            Ruaf,
            BlackDiv,
            Civilian,
        }

        public static BotFaction GetBotFaction(this IPlayer player)
        {
            var role = player.Profile.Info.Settings.Role;
            switch (role)
            {
                case WildSpawnType.vsRF:
                case WildSpawnType.vsRFSniper:
                case WildSpawnType.vsRFFight:
                    return BotFaction.Ruaf;
                case WildSpawnType.blackDivision:
                case WildSpawnType.followerBullyBlackDiv:
                case WildSpawnType.pmcBotBlackDiv:
                case WildSpawnType.pmcBotBlackDivSeason:
                    return BotFaction.BlackDiv;
                case WildSpawnType.civilian:
                    return BotFaction.Civilian;
                case WildSpawnType.pmcBot:
                    return BotFaction.Raider;
                case WildSpawnType.exUsec:
                case WildSpawnType.exUsecFree:
                    return BotFaction.Rogue;
                case WildSpawnType.sectantWarrior:
                case WildSpawnType.sectantPriest:
                case WildSpawnType.sectantPredvestnik:
                case WildSpawnType.sectantPrizrak:
                case WildSpawnType.sectantOni:
                    return BotFaction.Cultist;
                case WildSpawnType.bossBoarSniper:      // Kaban's sniper guards
                    return BotFaction.BossFollower;
            }

            // followerBully, followerKojaniy, followerTagilla, ... (named enum values only)
            if (role.ToString().StartsWith("follower", StringComparison.Ordinal)) return BotFaction.BossFollower;

            return BotFaction.None;
        }

        public static bool DidMainPlayerKill(this IPlayer player)
        {
            var aggressor = Il2.As<Player>(player)?.LastAggressor;
            if (aggressor == null)
            {
                return false;
            }

            var mainPlayer = GetMainPlayer();
            if (aggressor.ProfileId == mainPlayer.ProfileId)
            {
                return true;
            }

            return false;
        }

        public static bool DidTeammateKill(this IPlayer player)
        {
            var aggressor = Il2.As<Player>(player)?.LastAggressor;
            if (aggressor == null || string.IsNullOrEmpty(aggressor.GroupId))
            {
                return false;
            }

            var mainPlayer = GetMainPlayer();
            if (aggressor.ProfileId != mainPlayer.ProfileId && aggressor.GroupId == GetMainPlayer().GroupId)
            {
                return true;
            }

            return false;
        }

        public static bool IsBTRShooter(this IPlayer player)
        {
            return player.Profile.Side == EPlayerSide.Savage
                && player.Profile.Info.Settings.Role == WildSpawnType.shooterBTR;
        }

        public static bool HasCorpse(this Player player)
        {
            return player.Corpse != null;
        }

        public static bool IsHeadlessClient(this IPlayer player)
        {
            return player.Profile.Info.MemberCategory == EMemberCategory.UnitTest;
        }

        public static int? GetIntelLevel()
        {
            return PlayerProfile.Hideout.Areas
                .FirstOrDefault(a => a.AreaType == EAreaType.IntelligenceCenter)?.Level;
        }

        /// <summary>Template ids of everything on the wishlist.</summary>
        public static HashSet<string> GetWishListItems()
        {
            var ids = new HashSet<string>();
            foreach (var id in PlayerProfile.WishlistManager.GetWishlist().Keys.ToManagedList())
            {
                ids.Add(id.ToString());
            }

            return ids;
        }
        
        public static bool ShouldShowMapInRaid()
        {
            if (!Settings.RequireMapInInventory.Value || !IsInRaid()) return true;
            
            var player = GetMainPlayer();
            var currentLocation = player.Location;

            if (!MapLookUp.TryGetValue(currentLocation, out var id))
            {
                // asked every frame, say it once
                if (_warnedLocation != currentLocation)
                {
                    _warnedLocation = currentLocation;
                    Plugin.Log.LogWarning($"There is no map item for location {currentLocation}, the map is shown without one");
                }

                return true;
            }
                    
            var isMapInInventory = player.Inventory.Equipment
                .GetAllItems()
                .ToManagedList()
                .Exists(m => m.TemplateId.ToString() == id);
            
            return isMapInInventory;
        }
    }
}
