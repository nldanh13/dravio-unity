namespace Dravio
{
    /// <summary>
    /// UI colour tokens of Docs/DRAVIO_UI_UX_DESIGN_SPEC.md section 1.1 (Cozy Ancient Fantasy: parchment, wood, antique gold,
    /// teal actions). Pure data so the .NET tests can check contrast; Unity code converts with its own helper.
    /// The colours are the Ancient Meadow defaults; a theme pack may replace them before the HUD is built
    /// (SanctuaryThemeController), so a new UI skin needs no code change. <see cref="ResetDefaults"/> restores them.
    /// </summary>
    public static class DravioUiTokens
    {
        public static DravioPalette.Rgb SurfaceParchment=new DravioPalette.Rgb(0xF7,0xEB,0xD2);
        public static DravioPalette.Rgb SurfaceParchmentAlt=new DravioPalette.Rgb(0xED,0xE0,0xC2);
        public static DravioPalette.Rgb SurfaceLocked=new DravioPalette.Rgb(0xD8,0xC7,0xA4);
        public static DravioPalette.Rgb BorderWoodDark=new DravioPalette.Rgb(0x6E,0x47,0x2B);
        public static DravioPalette.Rgb BorderWoodLight=new DravioPalette.Rgb(0x9C,0x6B,0x43);
        public static DravioPalette.Rgb AccentAntiqueGold=new DravioPalette.Rgb(0xD9,0xA7,0x4A);
        public static DravioPalette.Rgb ActionTealPrimary=new DravioPalette.Rgb(0x2E,0xA6,0xA2);
        public static DravioPalette.Rgb ActionTealHover=new DravioPalette.Rgb(0x3B,0xC2,0xBD);
        public static DravioPalette.Rgb ActionUnlockGold=new DravioPalette.Rgb(0xE8,0xB2,0x3B);
        public static DravioPalette.Rgb ActionWarmDanger=new DravioPalette.Rgb(0xC7,0x5B,0x3E);
        public static DravioPalette.Rgb TextInkPrimary=new DravioPalette.Rgb(0x3B,0x28,0x1B);
        public static DravioPalette.Rgb TextInkSecondary=new DravioPalette.Rgb(0x75,0x5A,0x44);
        public static DravioPalette.Rgb StatusSuccess=new DravioPalette.Rgb(0x4C,0x9A,0x3F);
        public static DravioPalette.Rgb StatusAstral=new DravioPalette.Rgb(0x64,0x58,0xC8);
        public static DravioPalette.Rgb BackdropDim=new DravioPalette.Rgb(0x14,0x22,0x38);
        public const float BackdropAlpha=.40f;
        static readonly DravioPalette.Rgb[] Defaults={SurfaceParchment,SurfaceParchmentAlt,SurfaceLocked,BorderWoodDark,BorderWoodLight,AccentAntiqueGold,ActionTealPrimary,ActionTealHover,ActionUnlockGold,ActionWarmDanger,TextInkPrimary,TextInkSecondary,StatusSuccess,StatusAstral,BackdropDim};
        /// <summary>Back to the Ancient Meadow colours (theme switch, tests).</summary>
        public static void ResetDefaults()
        {
            int i=0;
            SurfaceParchment=Defaults[i++];
            SurfaceParchmentAlt=Defaults[i++];
            SurfaceLocked=Defaults[i++];
            BorderWoodDark=Defaults[i++];
            BorderWoodLight=Defaults[i++];
            AccentAntiqueGold=Defaults[i++];
            ActionTealPrimary=Defaults[i++];
            ActionTealHover=Defaults[i++];
            ActionUnlockGold=Defaults[i++];
            ActionWarmDanger=Defaults[i++];
            TextInkPrimary=Defaults[i++];
            TextInkSecondary=Defaults[i++];
            StatusSuccess=Defaults[i++];
            StatusAstral=Defaults[i++];
            BackdropDim=Defaults[i++];
        }


        /// <summary>Spec 1.2: minimum touch target (canvas units at the 1920×1080 reference).</summary>
        public const float MinTouch=52f;
        public const float SafeMargin=24f, Gap=12f, PanelPadding=20f;
    }
}
