using Microsoft.Xna.Framework;
using StardewValley;
using StardewMate.Mod.Persistence;

namespace StardewMate.Mod.Appearance;

internal static class CompanionAppearanceService
{
    public static CompanionAppearanceData FromFarmer(Farmer farmer)
    {
        return new CompanionAppearanceData
        {
            IsMale = farmer.IsMale,
            Skin = farmer.skin.Value,
            Hair = farmer.getHair(),
            Accessory = farmer.accessory.Value,
            Shirt = farmer.GetShirtId(),
            Pants = farmer.GetPantsId(),
            Shoes = farmer.shoes.Value,
            HairColor = Pack(farmer.hairstyleColor.Value),
            PantsColor = Pack(farmer.pantsColor.Value)
        };
    }

    public static void Apply(Farmer farmer, CompanionAppearanceData appearance)
    {
        farmer.changeGender(appearance.IsMale);
        farmer.changeSkinColor(Math.Clamp(appearance.Skin, 0, 23));
        farmer.changeHairStyle(Math.Max(0, appearance.Hair));
        farmer.changeAccessory(Math.Clamp(appearance.Accessory, -1, 29));
        farmer.changeShirt(string.IsNullOrWhiteSpace(appearance.Shirt) ? "0" : appearance.Shirt);
        farmer.changePantStyle(string.IsNullOrWhiteSpace(appearance.Pants) ? "0" : appearance.Pants);
        farmer.changeShoeColor(string.IsNullOrWhiteSpace(appearance.Shoes) ? "0" : appearance.Shoes);
        farmer.changeHairColor(Unpack(appearance.HairColor));
        farmer.changePantsColor(Unpack(appearance.PantsColor));
    }

    public static uint Pack(Color color)
    {
        return ((uint)color.A << 24)
            | ((uint)color.R << 16)
            | ((uint)color.G << 8)
            | color.B;
    }

    public static Color Unpack(uint value)
    {
        return new Color(
            (byte)((value >> 16) & 0xFF),
            (byte)((value >> 8) & 0xFF),
            (byte)(value & 0xFF),
            (byte)((value >> 24) & 0xFF));
    }

    public static string Signature(CompanionAppearanceData appearance)
    {
        return string.Join(
            "|",
            appearance.IsMale,
            appearance.Skin,
            appearance.Hair,
            appearance.Accessory,
            appearance.Shirt,
            appearance.Pants,
            appearance.Shoes,
            appearance.HairColor,
            appearance.PantsColor);
    }
}
