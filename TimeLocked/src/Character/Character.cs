using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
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

    protected abstract Dictionary<string, string> CreateCharacterDialogue();

    protected void RegisterCharacterDialogue(AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.IsEquivalentTo($"Characters/Dialogue/{GetUniqueName()}")) return;
        Mod.Monitor.Log($"Loading {e.NameWithoutLocale}", LogLevel.Warn);
        e.LoadFrom(() =>
        {
            var data = CreateCharacterDialogue();
            return data;
        }, AssetLoadPriority.Medium);
    }

    protected abstract CharacterData CreateCharacterData();

    protected void RegisterCharacterData(AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.IsEquivalentTo("Data/Characters")) return;
        Mod.Monitor.Log($"Loading {e.NameWithoutLocale}", LogLevel.Warn);
        e.Edit(asset =>
        {
            var data = asset.AsDictionary<string, CharacterData>().Data;
            data[GetUniqueName()] = CreateCharacterData();
        });
    }
}