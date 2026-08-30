namespace StardewMate.Mod.Persistence;

public sealed class CompanionAppearanceData
{
    public bool IsMale { get; set; } = true;

    public int Skin { get; set; }

    public int Hair { get; set; }

    public int Accessory { get; set; } = -1;

    public string Shirt { get; set; } = "0";

    public string Pants { get; set; } = "0";

    public string Shoes { get; set; } = "0";

    public uint HairColor { get; set; } = 0xFF5C3A2F;

    public uint PantsColor { get; set; } = 0xFF404863;

    public CompanionAppearanceData Copy()
    {
        return new CompanionAppearanceData
        {
            IsMale = this.IsMale,
            Skin = this.Skin,
            Hair = this.Hair,
            Accessory = this.Accessory,
            Shirt = this.Shirt,
            Pants = this.Pants,
            Shoes = this.Shoes,
            HairColor = this.HairColor,
            PantsColor = this.PantsColor
        };
    }
}
