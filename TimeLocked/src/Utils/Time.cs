using System;
using System.Diagnostics.CodeAnalysis;
using StardewValley;

namespace TimeLocked.Utils;

public static class Time
{
    /// <summary>
    ///     Ensures that the inout parameters end up in their allowed/meaningful ranges.
    ///     This does not affect the Game, it is only a normalization inout utility.
    ///     To affect the Game, see <see cref="WarpInTime" />.
    /// </summary>
    /// <remarks>
    ///     Going back before the very first day loops back to winter year 1.
    ///     This is by design to avoid having to throw exceptions and provide a fast way to year 2.
    /// </remarks>
    /// <param name="day">Negative and/or arbitrary large values are allowed.</param>
    /// <param name="season">Negative and/or arbitrary large values are allowed.</param>
    /// <param name="year">Negative and/or arbitrary large values are allowed.</param>
    [SuppressMessage("ReSharper", "MemberCanBePrivate.Global")]
    public static void NormalizeDate(ref int day, ref int season, ref int year)
    {
        // In C# it appears that:  -7 % 4 == -3  (mirror? symmetric?)
        season += Math.DivRem(day - 1, 28, out day);
        // … so we patch DivRem to our needs:  -7 % 4 == 1  (cyclic? cyclomatic?)
        if (day < 0)
        {
            day += 28;
            season--;
        }

        day++; // go back to 1-indexed days

        year += Math.DivRem(season, 4, out season);
        if (season < 0)
        {
            season += 4;
            year--;
        }

        // Feature: quickly go to year 2 by going backward the first day, then forward.
        if (year < 1) year = 1; // also, don't let stardew explode on negative years
    }

    /// <summary>
    ///     Warps the player relatively in time, adding offsets to the current day.
    ///     Allows negative and large values for each of its parameters.
    ///     Will not go back before the first day.  Instead, it will loop back from the winter of year 1.
    ///     This quirk allows a quick 2-step warp to the second year, from day one, which is nice.
    /// </summary>
    public static void WarpInTime(int days = 0, int seasons = 0, int years = 0)
    {
        var day = Game1.dayOfMonth + days;
        var season = Game1.seasonIndex + seasons;
        var year = Game1.year + years;

        NormalizeDate(ref day, ref season, ref year);

        Game1.dayOfMonth = day;
        Game1.season = (Season)season;
        Game1.year = year;
    }
}