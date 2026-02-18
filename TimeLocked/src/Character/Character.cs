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
    protected readonly IMod Mod;

    protected Character(
        IMod mod,
        IModHelper helper
    )
    {
        Mod = mod;
        Helper = helper;

        Helper.Events.Content.AssetRequested += Content_AssetRequested;
    }

    protected void Content_AssetRequested(object sender, AssetRequestedEventArgs e)
    {
        // Scouting dev dump
        // if (e.NameWithoutLocale.StartsWith("Characters"))
        //     Mod.Monitor.Log($"Asset Requested: {e.NameWithoutLocale}", LogLevel.Info);

        RegisterCharacterOverworldSprites(e);
        RegisterCharacterPortraitSprites(e);
        RegisterCharacterSchedules(e);
        RegisterCharacterDialogue(e);
        RegisterCharacterData(e);
    }

    /// <summary>
    /// Must be unique amongst children of this class (in this mod I guess, so…).
    /// I don't like this, anyway.
    /// I don't like Reflection to get the namespaced name of the child class either.
    /// This is how it is for now. 
    /// </summary>
    protected abstract string GetShortName();

    protected string GetUniqueName()
    {
        return $"{Mod.ModManifest.UniqueID}_{GetShortName()}";
    }

    protected void RegisterCharacterOverworldSprites(AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.IsEquivalentTo($"Characters/{GetUniqueName()}")) return;
        //Mod.Monitor.Log($"Registering {GetShortName()} into {e.NameWithoutLocale}", LogLevel.Info);
        e.LoadFromModFile<Texture2D>($"assets/{GetShortName()}/Overworld.png", AssetLoadPriority.Medium);
    }

    protected void RegisterCharacterPortraitSprites(AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.IsEquivalentTo($"Portraits/{GetUniqueName()}")) return;
        //Mod.Monitor.Log($"Registering {GetShortName()} into {e.NameWithoutLocale}", LogLevel.Info);
        e.LoadFromModFile<Texture2D>($"assets/{GetShortName()}/Portraits.png", AssetLoadPriority.Medium);
    }

    protected abstract CharacterData CreateCharacterData();

    protected void RegisterCharacterData(AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.IsEquivalentTo("Data/Characters")) return;
        //Mod.Monitor.Log($"Registering {GetShortName()} into {e.NameWithoutLocale}", LogLevel.Info);
        e.Edit(asset =>
        {
            var data = asset.AsDictionary<string, CharacterData>().Data;
            data[GetUniqueName()] = CreateCharacterData();
        });
    }

    protected abstract Dictionary<string, string> CreateCharacterDialogue();

    protected void RegisterCharacterDialogue(AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.IsEquivalentTo($"Characters/Dialogue/{GetUniqueName()}")) return;
        //Mod.Monitor.Log($"Registering {GetShortName()} into {e.NameWithoutLocale}", LogLevel.Info);
        e.LoadFrom(CreateCharacterDialogue, AssetLoadPriority.Medium);
    }

    // Investigate this ; this code is probably wrong.
    // Anyway this whole Character class is never used at all in the mod for now.
    // Perhaps someday, Groundhog will emerge in the backwoods? Or nexus?
    protected void RegisterCharacterSchedules(AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.IsEquivalentTo($"Characters/schedules/{GetUniqueName()}")) return;

        Mod.Monitor.Log($"Registering {GetShortName()} into {e.NameWithoutLocale}", LogLevel.Info);

        e.LoadFrom(() =>
        {
            var data = new Dictionary<string, string>
            {
                ["spring"] = "610 FarmHouse 9 9"
            };
            return data;
        }, AssetLoadPriority.Medium);
    }
}