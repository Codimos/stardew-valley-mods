using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.Characters;

namespace TimeLocked.Character;

[SuppressMessage("ReSharper", "MemberCanBePrivate.Global")]
public abstract class Character
{
    protected readonly IModHelper Helper;
    protected readonly string Id;
    protected readonly IMod Mod;

    protected Character(
        IMod mod,
        IModHelper helper,
        string id
    )
    {
        Mod = mod;
        Helper = helper;
        Id = id;
        
        Helper.Events.Content.AssetRequested += Content_AssetRequested;
    }

    protected void Content_AssetRequested(object sender, AssetRequestedEventArgs e)
    {
        RegisterCharacterOverworldSprites(e);
        RegisterCharacterPortraitSprites(e);
        RegisterCharacterSchedules(e);
        RegisterCharacterDialogue(e);
        RegisterCharacterData(e);
    }

    protected abstract string GetShortName();

    protected string GetUniqueName()
    {
        return $"{Mod.ModManifest.UniqueID}_{GetShortName()}";
    }
    
    protected void RegisterCharacterOverworldSprites(AssetRequestedEventArgs e)
    {
        // Dev dump
        // if (e.NameWithoutLocale.StartsWith("Characters"))
        //     Mod.Monitor.Log($"Loading {e.NameWithoutLocale}", LogLevel.Info);
        
        if (!e.NameWithoutLocale.IsEquivalentTo($"Characters/{GetUniqueName()}")) return;
        //Mod.Monitor.Log($"Loading {e.NameWithoutLocale}", LogLevel.Warn);
        e.LoadFromModFile<Texture2D>($"assets/{GetShortName()}/Overworld.png", AssetLoadPriority.Medium);
    }
    
    protected void RegisterCharacterPortraitSprites(AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.IsEquivalentTo($"Portraits/{GetUniqueName()}")) return;
        //Mod.Monitor.Log($"Loading {e.NameWithoutLocale}", LogLevel.Warn);
        e.LoadFromModFile<Texture2D>($"assets/{GetShortName()}/Portraits.png", AssetLoadPriority.Medium);
    }
    
    // TODO: this is not loaded ?
    protected void RegisterCharacterSchedules(AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.IsEquivalentTo($"Characters/schedules/{GetUniqueName()}")) return;
        Mod.Monitor.Log($"Loading {e.NameWithoutLocale}", LogLevel.Warn);
        e.LoadFrom(() =>
        {
            var data = new Dictionary<string, string>
            {
                ["spring"] = "610 FarmHouse 9 9"
            };
            return data;
        }, AssetLoadPriority.Medium);
    }
    
    protected void RegisterCharacterDialogue(AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.IsEquivalentTo($"Characters/Dialogue/{GetUniqueName()}")) return;
        Mod.Monitor.Log($"Loading {e.NameWithoutLocale}", LogLevel.Warn);
        e.LoadFrom(() =>
        {
            // See https://stardewvalleywiki.com/Modding:Dialogue#Format
            // FIXME: move to child class CreateCharacterDialogue()
            var data = new Dictionary<string, string>
            {
                ["Mon"] = $"People do not truly hate mondays." +
                          $"#$b" +
                          $"#They hate exploitative systems.",
                          // $"#$e" +
                          // $"#$action OpenShop {TimeLocked.GroundhogShopId}",
                ["Tue"] = "Monday was yesterwhen.",
                ["Wed"] = "It is the wedding day.",
                ["Thu"] = "Yoba is quite generous.",
                ["Fri"] = "...",
                ["Sat"] = "Saturday night live will be on again today.",
                ["Sun"] = $"This is a great day." +
                          $"#$b" +
                          $"#Truly sublime." +
                          $"#$b" +
                          $"#And my friend is in town for the day!"
                          // $"#$e" +
                          // $"#$action OpenShop {TimeLocked.GroundhogShopId}",  // not allowed
            };
            return data;
        }, AssetLoadPriority.Medium);
    }
    
    protected void RegisterCharacterData(AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.IsEquivalentTo("Data/Characters")) return;
        Mod.Monitor.Log($"Loading {e.NameWithoutLocale}", LogLevel.Warn);
        e.Edit(asset =>
        {
            var data = asset.AsDictionary<string, CharacterData>().Data;
            data[GetUniqueName()] = new CharacterData
            {
                // FIXME: move to child class CreateCharacterData()
                DisplayName = "Phil",
                BirthSeason = Season.Spring,
                BirthDay = 3,
                HomeRegion = "Other",
                Language = NpcLanguage.Default,
                Gender = Gender.Male,
                Age = NpcAge.Adult,
                Manner = NpcManner.Neutral,
                SocialAnxiety = NpcSocialAnxiety.Outgoing,
                Optimism = NpcOptimism.Positive,
                IsDarkSkinned = false,
                CanBeRomanced = false,
                Calendar = CalendarBehavior.HiddenAlways,
                SocialTab = SocialTabBehavior.HiddenAlways,
                CanSocialize = "TRUE",
                CanReceiveGifts = false,
                CanGreetNearbyCharacters = false,
                // CanCommentOnPurchasedShopItems = null,
                CanVisitIsland = "FALSE",
                IntroductionsQuest = false,
                ItemDeliveryQuests = "FALSE",
                PerfectionScore = false,
                EndSlideShow = EndSlideShowBehavior.Hidden,
                // SpouseAdopts = null,
                // SpouseWantsChildren = null,
                // SpouseGiftJealousy = null,
                // SpouseGiftJealousyFriendshipChange = 0,
                // SpouseRoom = null,
                // SpousePatio = null,
                // SpouseFloors = null,
                // SpouseWallpapers = null,
                DumpsterDiveFriendshipEffect = 15, // it enjoys seeing you rummage through trash
                DumpsterDiveEmote = 2, // au pif
                // FriendsAndFamily = null,
                // FlowerDanceCanDance = null,
                // WinterStarGifts = null,
                WinterStarParticipant = "FALSE",
                // UnlockConditions = null,
                SpawnIfMissing = true,
                Home = new List<CharacterHomeData>
                {
                    new()
                    {
                        Id = "TODOCHANGEME",
                        // Condition = null,
                        // Location = "Backwoods",
                        Location = "FarmHouse", // FIXME
                        Tile = new Point(7, 4),
                        Direction = "down"
                    }
                },
                // TextureName = null,
                // Appearance = null,
                // MugShotSourceRect = null,
                // Size = default,
                Breather = false,
                // BreathChestRect = null,
                // BreathChestPosition = null,
                // Shadow = null,
                // EmoteOffset = default,
                // ShakePortraits = null,
                // KissSpriteIndex = 0,
                // KissSpriteFacingRight = false,
                // HiddenProfileEmoteSound = null,
                // HiddenProfileEmoteDuration = 0,
                // HiddenProfileEmoteStartFrame = 0,
                // HiddenProfileEmoteFrameCount = 0,
                // HiddenProfileEmoteFrameDuration = 0,
                // FormerCharacterNames = null,
                // FestivalVanillaActorIndex = 0,
                // CustomFields = null
            };
        });
    }
}