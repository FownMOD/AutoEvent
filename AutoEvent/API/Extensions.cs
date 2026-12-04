using AdminToys;
using AutoEvent.API;
using AutoEvent.API.Enums;
using AutoEvent.Patches;
using CommandSystem;
using InventorySystem.Items.Pickups;
using InventorySystem.Items.ThrowableProjectiles;
using LabApi.Features.Permissions;
using LabApi.Features.Wrappers;
using Mirror;
using PlayerRoles;
using PlayerRoles.Ragdolls;
using PlayerStatsSystem;
using ProjectMER.Features;
using ProjectMER.Features.Serializable;
using SecretLabNAudio.Core;
using SecretLabNAudio.Core.Extensions;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using JailbirdItem = InventorySystem.Items.Jailbird.JailbirdItem;
using Object = UnityEngine.Object;

namespace AutoEvent.API
{
    public static class Extensions
    {
        public static bool JailbirdIsInvincible { get; set; } = true;
        public static List<JailbirdItem> InvincibleJailbirds { get; set; } = new List<JailbirdItem>();
        public enum LoadoutCheckMethods
        {
            HasRole,
            HasSomeItems,
            HasAllItems,
        }
        public static void AddAhp(this Player player, float amount, float limit = 75f, float decay = 1.2f, float efficacy = 0.7f, float sustain = 0f, bool persistant = false)
        {
            player.ReferenceHub.playerStats.GetModule<AhpStat>()
                .ServerAddProcess(amount, limit, decay, efficacy, sustain, persistant);
        }
        public static bool HasLoadout(this Player ply, List<Loadout> loadouts, LoadoutCheckMethods checkMethod = LoadoutCheckMethods.HasRole)
        {
            switch (checkMethod)
            {
                case LoadoutCheckMethods.HasRole:
                    return loadouts.Any(loadout => loadout.Roles.Any(role => role.Key == ply.Role));
                case LoadoutCheckMethods.HasAllItems:
                    return loadouts.Any(loadout => loadout.Items.All(item => ply.Items.Select(itm => itm.Type).Contains(item)));
                case LoadoutCheckMethods.HasSomeItems:
                    return loadouts.Any(loadout => loadout.Items.Any(item => ply.Items.Select(itm => itm.Type).Contains(item)));
            }

            return false;
        }
        public static bool IsWeapon(this Item item)
        {
            ItemCategory itemCategory = item.Category;
            switch (itemCategory)
            {
                case ItemCategory.Firearm:
                case ItemCategory.SpecialWeapon:
                    return true;
                default:
                    return false;
            }
        }
        public static bool IsWeapon(this ItemType itemType)
        {
            switch (itemType)
            {
                case ItemType.GunCOM15:
                case ItemType.GunCOM18:
                case ItemType.GunE11SR:
                case ItemType.GunFRMG0:
                case ItemType.GunLogicer:
                case ItemType.GunFSP9:
                case ItemType.GunRevolver:
                case ItemType.GunCrossvec:
                case ItemType.GunShotgun:
                case ItemType.GunSCP127:
                case ItemType.GunA7:
                case ItemType.GunAK:
                    return true;
                default:
                    return false;
            }
        }
        public static void GiveLoadout(this Player player, List<Loadout> loadouts, LoadoutFlags flags = LoadoutFlags.None)
        {
            Loadout loadout;
            if (loadouts.Count == 1)
            {
                loadout = loadouts[0];
                goto assignLoadout;
            }

            foreach (var loadout1 in loadouts.Where(x => x.Chance <= 0))
                loadout1.Chance = 1;

            int totalChance = loadouts.Sum(x => x.Chance);

            for (int i = 0; i < loadouts.Count - 1; i++)
            {
                if (UnityEngine.Random.Range(0, totalChance) <= loadouts[i].Chance)
                {
                    loadout = loadouts[i];
                    goto assignLoadout;
                }
            }
            loadout = loadouts[loadouts.Count - 1];
        assignLoadout:
            GiveLoadout(player, loadout, flags);
        }

        public static void GiveLoadout(this Player player, Loadout loadout, LoadoutFlags flags = LoadoutFlags.None)
        {
            RoleTypeId role = RoleTypeId.None;
            RoleSpawnFlags respawnFlags = RoleSpawnFlags.None;
            if (!(loadout.Roles is null) && loadout.Roles.Count > 0 && !flags.HasFlag(LoadoutFlags.IgnoreRole))
            {
                if (flags.HasFlag(LoadoutFlags.UseDefaultSpawnPoint))
                    respawnFlags |= RoleSpawnFlags.UseSpawnpoint;
                if (flags.HasFlag(LoadoutFlags.DontClearDefaultItems))
                    respawnFlags |= RoleSpawnFlags.AssignInventory;

                if (loadout.Roles.Count == 1)
                {
                    role = loadout.Roles.First().Key;
                    goto assignRole;
                }
                else
                {
                    List<KeyValuePair<RoleTypeId, int>> list = loadout.Roles.ToList<KeyValuePair<RoleTypeId, int>>();
                    int roleTotalChance = list.Sum(x => x.Value);
                    for (int i = 0; i < list.Count - 1; i++)
                    {
                        if (UnityEngine.Random.Range(0, roleTotalChance) <= list[i].Value)
                        {
                            role = list[i].Key;
                            goto assignRole;
                        }
                    }

                    role = list[list.Count - 1].Key;
                    goto assignRole;
                }

            assignRole:
                if (AutoEvent.Singleton.Config.IgnoredRoles.Contains(role))
                {
                    DebugLogger.LogDebug(
                        "AutoEvent is trying to set a player to a role that is apart of IgnoreRoles. This is probably an error. The plugin will instead set players to the lobby role to prevent issues.",
                        LogLevel.Error, true);
                    role = AutoEvent.Singleton.Config.LobbyRole;
                }

                player.SetRole(role, (RoleChangeReason)respawnFlags);
            }
            if (!flags.HasFlag(LoadoutFlags.DontClearDefaultItems))
            {
                player.ClearInventory();
            }

            if (!(loadout.Items is null) && loadout.Items.Count > 0 && !flags.HasFlag(LoadoutFlags.IgnoreItems))
            {
                foreach (var item in loadout.Items)
                {
                    if (flags.HasFlag(LoadoutFlags.IgnoreWeapons) && item.IsWeapon())
                        continue;

                    player.AddItem(item);
                }
            }

            if ((loadout.InfiniteAmmo != AmmoMode.None && !flags.HasFlag(LoadoutFlags.IgnoreInfiniteAmmo)) || flags.HasFlag(LoadoutFlags.ForceInfiniteAmmo) || flags.HasFlag(LoadoutFlags.ForceEndlessClip))
            {
                player.GiveInfiniteAmmo(AmmoMode.InfiniteAmmo);
            }
            if (loadout.Health != 0 && !flags.HasFlag(LoadoutFlags.IgnoreHealth))
                player.Health = loadout.Health;
            if (loadout.Health == -1 && !flags.HasFlag(LoadoutFlags.IgnoreGodMode))
            {
                player.IsGodModeEnabled = true;
            }

            if (!(loadout.ArtificialHealth is null) && loadout.ArtificialHealth.MaxAmount > 0 && !flags.HasFlag(LoadoutFlags.IgnoreAHP))
            {
                loadout.ArtificialHealth.ApplyToPlayer(player);
            }

            if (!flags.HasFlag(LoadoutFlags.IgnoreStamina) && loadout.Stamina != 0)
            {
                player.ReferenceHub.playerStats.GetModule<StaminaStat>().AddAmount(loadout.Stamina);
            }
            else
            {
                StaminaUsage.SetPlayerStaminaUsage(player, false);
            }

            if (loadout.Size != Vector3.one && !flags.HasFlag(LoadoutFlags.IgnoreSize))
            {
                player.Scale = loadout.Size;
            }

            if (!(loadout.Effects is null) && loadout.Effects.Count > 0 && !flags.HasFlag(LoadoutFlags.IgnoreEffects))
            {
                foreach (var effect in loadout.Effects)
                {
                    player.EnableEffect(effect, effect.Intensity, effect.Duration);
                }
            }
        }

        public static void SetPlayerAhp(this Player player, float amount, float limit = 75, float decay = 1.2f,
            float efficacy = 0.7f, float sustain = 0, bool persistant = false)
        {
            if (amount > 100) amount = 100;

            player.ReferenceHub.playerStats.GetModule<AhpStat>()
                .ServerAddProcess(amount, limit, decay, efficacy, sustain, persistant);
        }

        public static Dictionary<Player, AmmoMode> InfiniteAmmoList = new Dictionary<Player, AmmoMode>();
        public static void GiveInfiniteAmmo(this Player player, AmmoMode ammoMode)
        {
            if (ammoMode == AmmoMode.None)
            {
                if (InfiniteAmmoList is null || InfiniteAmmoList.Count < 1 || !InfiniteAmmoList.ContainsKey(player))
                    return;
                InfiniteAmmoList.Remove(player);
                return;
            }

            if (InfiniteAmmoList.ContainsKey(player))
            {
                InfiniteAmmoList[player] = ammoMode;
            }
            else
            {
                InfiniteAmmoList.Add(player, ammoMode);
            }

            foreach (ItemType ammoType in Enum.GetValues(typeof(ItemType)))
            {
                if (ammoType == ItemType.None)
                    continue;
                if (!ammoType.IsAmmo())
                    continue;

                player.SetAmmo(ammoType, 100);
            }
        }
        public static bool IsAmmo(this ItemType itemType)
        {
            switch (itemType)
            {
                case ItemType.Ammo9x19:
                case ItemType.Ammo44cal:
                case ItemType.Ammo762x39:
                case ItemType.Ammo556x45:
                case ItemType.Ammo12gauge:
                    return true;
                default:
                    return false;
            }
        }
        public static bool CheckPermission(this ICommandSender commandSender, string pername)
        {
            if (!Player.TryGet(commandSender, out Player player))
                return false;
            return player.HasPermission(pername);
        }
        public static void TeleportEnd()
        {
            foreach (Player player in Player.List)
            {
                player.SetRole(AutoEvent.Singleton.Config.LobbyRole);
                player.GiveInfiniteAmmo(AmmoMode.None);
                player.IsGodModeEnabled = false;
                player.Scale = new Vector3(1, 1, 1);
                player.Position = new Vector3(39.332f, 314.112f, -31.922f);
                player.ClearInventory();
            }
        }

        public static bool IsExistsMap(string schematicName, out string response)
        {
            try
            {
                if (MapUtils.GetSchematicDataByName(schematicName) is null)
                {
                    // Map is not installed for ProjectMER
                    response = $"You need to download the map {schematicName} to run this mini-game.\n" +
                               $"Download and install Schematics.tar.gz from the github.";
                    return false;
                }

                // The latest ProjectMER and Schematics are installed
                response = $"The map {schematicName} exist and can be used.";
                return true;
            }
            catch (Exception _)
            {
                // The old version of ProjectMER is installed
                if (AppDomain.CurrentDomain.GetAssemblies().Any(x => x.FullName.ToLower().Contains("projectmer")))
                {
                    response = $"You have installed the old version of 'ProjectMER' and cannot run this mini-game.\n" +
                               $"Install the latest version of 'ProjectMER'.";
                    return false;
                }
            }

            // The MER is not installed
            response = $"You need to download the 'ProjectMER' to run this mini-game.\n" +
                       $"Link: https://github.com/Smer4k/ProjectMER";
            return false;
        }

        public static MapObject LoadMap(string schematicName, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            try
            {
                var schematicObject = ObjectSpawner.SpawnSchematic(schematicName, pos, rot, scale);

                return new MapObject()
                {
                    AttachedBlocks = schematicObject.AttachedBlocks.ToList(),
                    GameObject = schematicObject.gameObject
                };
            }
            catch (Exception e)
            {
                DebugLogger.LogDebug("An error occured at LoadMap.", LogLevel.Warn, true);
                DebugLogger.LogDebug($"{e}");
            }

            return null;
        }

        public static GameObject CreatePlatformByParent(GameObject parent, Vector3 position)
        {
            AdminToys.PrimitiveObjectToy prim = parent.GetComponent<AdminToys.PrimitiveObjectToy>();
            var obj = ObjectSpawner.SpawnPrimitive(new SerializablePrimitive()
            {
                PrimitiveType = prim.PrimitiveType,
                Position = position,
                Scale = parent.transform.localScale,
                Color = prim.MaterialColor.ToHex()
            });

            NetworkServer.Spawn(obj.gameObject);
            return obj.gameObject;
        }

        public static void UnLoadMap(MapObject mapObject)
        {
            mapObject.Destroy();
        }

        public static void CleanUpAll()
        {
            foreach (var item in Object.FindObjectsOfType<ItemPickupBase>())
            {
                Object.Destroy(item.gameObject);
            }

            foreach (var ragdoll in Object.FindObjectsOfType<BasicRagdoll>())
            {
                Object.Destroy(ragdoll.gameObject);
            }
        }

        public static void Broadcast(string text, ushort time)
        {
            Server.ClearBroadcasts();
            Server.SendBroadcast(text, time);
        }

        public static void GrenadeSpawn(Vector3 pos, float scale = 1f, float fuseTime = 1f, float radius = 1f)
        {
            ExplosiveGrenadeProjectile explosiveGrenadeProjectile = (ExplosiveGrenadeProjectile)Pickup.Create(ItemType.GrenadeHE, pos);
            explosiveGrenadeProjectile.GameObject.transform.localScale = new Vector3(scale, scale, scale);
            explosiveGrenadeProjectile.MaxRadius = radius;
            TimeGrenade timeGrenade = explosiveGrenadeProjectile.Base as TimeGrenade;
            timeGrenade.TargetTime = fuseTime;
            explosiveGrenadeProjectile.Spawn();
            explosiveGrenadeProjectile.FuseEnd();
        }

        public static AudioPlayer PlayAudio(string fileName, byte volume, bool isLoop)
        {
            AudioPlayer audioPlayer = AudioPlayer.Create(SpeakerSettings.GloballyAudible);
            audioPlayer.Volume = volume;
            string MusicFile = Path.Combine(AutoEvent.Singleton.Config.MusicDirectoryPath, fileName);
            audioPlayer.UseFile(MusicFile, isLoop, volume);
            return audioPlayer;
        }

        public static void PauseAudio(AudioPlayer audioPlayer)
        {
            if (audioPlayer is null)
            {
                DebugLogger.LogDebug($"[PauseAudio] The AudioPlayer is null");
            }

            try
            {
                audioPlayer.IsPaused = true;
            }
            catch { }
        }

        public static void ResumeAudio(AudioPlayer audioPlayer)
        {
            if (audioPlayer is null)
            {
                DebugLogger.LogDebug($"[PauseAudio] The AudioPlayer is null");
            }

            try
            {
                audioPlayer.IsPaused = false;
            }
            catch { }
        }

        public static void StopAudio(AudioPlayer audioPlayer)
        {
            if (audioPlayer is null)
            {
                DebugLogger.LogDebug($"[StopAudio] The AudioPlayer is null");
            }

            try
            {
                audioPlayer?.Destroy();
            }
            catch (Exception e)
            {
                DebugLogger.LogDebug("An error occured at StopAudio.", LogLevel.Warn, true);
                DebugLogger.LogDebug($"{e}");
            }
        }
    }
}
