using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.GameData.Characters;

namespace TimeLocked.Character;

public class Groundhog : Character
{
    public Groundhog(IMod mod, IModHelper helper, string id) : base(mod, helper, id)
    {
    }

    protected override string GetShortName()
    {
        return "Groundhog";
    }

    protected override CharacterData CreateCharacterData()
    {
        return new CharacterData
        {
            // WIP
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
                    Id = $"{GetUniqueName()}_Home_1",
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
            Breather = false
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
    }

    protected override Dictionary<string, string> CreateCharacterDialogue()
    {
        // See https://stardewvalleywiki.com/Modding:Dialogue#Format
        return new Dictionary<string, string>
        {
            // HUGE WIP OBVIOUSLY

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
    }
}