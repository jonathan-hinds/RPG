using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using RPGClone.Services;
using RPGClone.Social;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using UnityEngine;

namespace RPGClone.CharacterSelection
{
    public sealed class MMOCloudCharacterRosterRepository : MMOCharacterRosterRepository
    {
        private const string BaseRosterKey = "character_roster_json";

        private static string RosterKey => $"{BaseRosterKey}_{MMOSocialIdentityService.AccountId}";

        public async Task<MMOCharacterRosterSaveData> LoadAsync()
        {
            await PrepareCloudSaveAsync("load");
            MMOCharacterRosterSaveData roster = await RPGClone.Multiplayer.MMORealmApi.SendAsync<MMOCharacterRosterSaveData>("/v1/roster");
            roster.characters ??= new List<MMOCharacterSaveData>();
            return roster;
        }

        public async Task SaveAsync(MMOCharacterRosterSaveData roster)
        {
            roster ??= new MMOCharacterRosterSaveData();
            roster.characters ??= new List<MMOCharacterSaveData>();
            await PrepareCloudSaveAsync("save");
            await RPGClone.Multiplayer.MMORealmApi.SendAsync<MMOCharacterRosterSaveData>("/v1/roster", roster);
        }

        private static async Task PrepareCloudSaveAsync(string operation)
        {
            if (!MMOSocialIdentityService.IsAuthenticated)
            {
                throw new InvalidOperationException($"Cloud character roster {operation} requires an authenticated account.");
            }

            await MMOUnityServicesBootstrap.InitializeAsync();
            MMOUnityServicesBootstrap.RefreshAuthenticationState();
            if (!MMOUnityServicesBootstrap.IsInitialized || !AuthenticationService.Instance.IsSignedIn)
            {
                throw new InvalidOperationException($"Cloud character roster {operation} requires an active Unity Authentication session.");
            }
        }
    }
}
