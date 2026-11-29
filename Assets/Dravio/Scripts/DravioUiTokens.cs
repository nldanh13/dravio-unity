namespace Dravio
{
    /// <summary>
    /// UI colour tokens of Docs/DRAVIO_UI_UX_DESIGN_SPEC.md section 1.1 (Cozy Ancient Fantasy: parchment, wood, antique gold,
    /// teal actions). Pure data so the .NET tests can check contrast; Unity code converts with its own helper.
    /// </summary>
    public static class DravioUiTokens
    {
        public static readonly DravioPalette.Rgb SurfaceParchment=new DravioPalette.Rgb(0xF7,0xEB,0xD2);
        public static readonly DravioPalette.Rgb SurfaceParchmentAlt=new DravioPalette.Rgb(0xED,0xE0,0xC2);
        public static readonly DravioPalette.Rgb SurfaceLocked=new DravioPalette.Rgb(0xD8,0xC7,0xA4);
        public static readonly DravioPalette.Rgb BorderWoodDark=new DravioPalette.Rgb(0x6E,0x47,0x2B);
        public static readonly DravioPalette.Rgb BorderWoodLight=new DravioPalette.Rgb(0x9C,0x6B,0x43);
        public static readonly DravioPalette.Rgb AccentAntiqueGold=new DravioPalette.Rgb(0xD9,0xA7,0x4A);
        public static readonly DravioPalette.Rgb ActionTealPrimary=new DravioPalette.Rgb(0x2E,0xA6,0xA2);
        public static readonly DravioPalette.Rgb ActionTealHover=new DravioPalette.Rgb(0x3B,0xC2,0xBD);
        public static readonly DravioPalette.Rgb ActionUnlockGold=new DravioPalette.Rgb(0xE8,0xB2,0x3B);
        public static readonly DravioPalette.Rgb ActionWarmDanger=new DravioPalette.Rgb(0xC7,0x5B,0x3E);
        public static readonly DravioPalette.Rgb TextInkPrimary=new DravioPalette.Rgb(0x3B,0x28,0x1B);
        public static readonly DravioPalette.Rgb TextInkSecondary=new DravioPalette.Rgb(0x75,0x5A,0x44);
        public static readonly DravioPalette.Rgb StatusSuccess=new DravioPalette.Rgb(0x4C,0x9A,0x3F);
        public static readonly DravioPalette.Rgb StatusAstral=new DravioPalette.Rgb(0x64,0x58,0xC8);
        public static readonly DravioPalette.Rgb BackdropDim=new DravioPalette.Rgb(0x14,0x22,0x38);
        public const float BackdropAlpha=.40f;

        /// <summary>Spec 1.2: minimum touch target (canvas units at the 1920×1080 reference).</summary>
        public const float MinTouch=52f;
        public const float SafeMargin=24f, Gap=12f, PanelPadding=20f;
    }
}
