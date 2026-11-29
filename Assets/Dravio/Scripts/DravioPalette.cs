using System;

namespace Dravio
{
    /// <summary>
    /// Warm parchment, wood and antique-gold palette shared by the 2D UI skin
    /// (<see cref="DravioVectorSkin"/>), the 3D diorama habitat plots and the diorama VFX tints.
    /// Pure data, no UnityEngine dependency, so the .NET integration tests can check contrast.
    /// </summary>
    public static class DravioPalette
    {
        public readonly struct Rgb
        {
            public readonly byte R,G,B;
            public Rgb(byte r,byte g,byte b){R=r;G=g;B=b;}
            public override string ToString()=>$"#{R:X2}{G:X2}{B:X2}";
        }

        // Parchment (text, highlights, reward fills).
        public static readonly Rgb ParchmentLight=new Rgb(0xF7,0xEB,0xD2);   // spec 9: cream parchment #F7EBD2
        public static readonly Rgb Parchment=new Rgb(238,220,178);
        public static readonly Rgb ParchmentShadow=new Rgb(206,180,132);

        // Wood (button and panel bodies; dark enough for parchment text).
        public static readonly Rgb WoodLight=new Rgb(160,108,66);
        public static readonly Rgb Wood=new Rgb(0x6E,0x47,0x2B);             // spec 9: rounded wood frame #6E472B
        public static readonly Rgb WoodDark=new Rgb(78,50,30);
        public static readonly Rgb WoodDeep=new Rgb(46,30,19);

        // Antique gold (rims, dividers, ornaments).
        public static readonly Rgb GoldLight=new Rgb(240,214,150);
        public static readonly Rgb Gold=new Rgb(0xD9,0xA7,0x4A);             // spec 9: antique gold rim #D9A74A
        public static readonly Rgb GoldDark=new Rgb(122,88,42);

        // Build-mode soft glow on empty plots (spec 9): warm on the islands, cyan in the abyss.
        public static readonly Rgb BuildGlow=new Rgb(0xFF,0xE3,0x7D);
        public static readonly Rgb BuildGlowAbyss=new Rgb(0x3A,0xF2,0xFF);
        public static Rgb BuildGlowFor(DioramaAnchor zone)=>zone==DioramaAnchor.AquaticAbyss?BuildGlowAbyss:BuildGlow;

        // Ink for text on parchment.
        public static readonly Rgb Ink=new Rgb(38,26,16);

        // Accents kept for rarity / state cues, warmed toward the parchment family.
        public static readonly Rgb Moss=new Rgb(98,140,82);
        public static readonly Rgb Teal=new Rgb(82,146,158);
        public static readonly Rgb Ember=new Rgb(186,84,58);
        public static readonly Rgb Amethyst=new Rgb(146,110,176);
        public static readonly Rgb Slate=new Rgb(122,132,128);

        /// <summary>Gradient pairs (bottom, top) for each <see cref="DravioVectorSkin"/> frame kind.</summary>
        public static void FrameFill(string kind,out Rgb bottom,out Rgb top)
        {
            switch(kind)
            {
                case "reward":bottom=ParchmentShadow;top=ParchmentLight;return;
                case "secondary":bottom=WoodDeep;top=WoodDark;return;
                case "danger":bottom=new Rgb(92,34,26);top=new Rgb(146,62,42);return;
                case "panel":bottom=ParchmentLight;top=ParchmentLight;return;
                case "header":case "card":case "notice":
                case "progress_frame":
                    bottom=WoodDeep;top=new Rgb(64,42,26);return;
                default:
                    if(kind!=null && kind.StartsWith("slot",StringComparison.Ordinal)){bottom=WoodDeep;top=new Rgb(64,42,26);return;}
                    bottom=WoodDark;top=Wood;return; // primary
            }
        }

        /// <summary>Text colour the HUD uses on a frame kind.</summary>
        public static Rgb TextOn(string kind)=>(kind=="reward" || kind=="panel")?Ink:ParchmentLight;

        /// <summary>Element tint for 3D diorama plots: the element hue pulled toward parchment so plots sit in the palette.</summary>
        public static Rgb ElementTint(string element)
        {
            Rgb hue=element switch
            {
                "Fire"=>new Rgb(222,128,70),
                "Water"=>new Rgb(92,164,196),
                "Sky"=>new Rgb(176,186,226),
                _=>new Rgb(128,176,92),
            };
            return Mix(hue,Parchment,.25f);
        }

        public static Rgb Mix(Rgb a,Rgb b,float t)
        {
            t=t<0?0:t>1?1:t;
            return new Rgb((byte)Math.Round(a.R+(b.R-a.R)*t),(byte)Math.Round(a.G+(b.G-a.G)*t),(byte)Math.Round(a.B+(b.B-a.B)*t));
        }

        static double Lin(byte c){double s=c/255.0;return s<=.03928?s/12.92:Math.Pow((s+.055)/1.055,2.4);}
        public static double Luminance(Rgb c)=>.2126*Lin(c.R)+.7152*Lin(c.G)+.0722*Lin(c.B);
        /// <summary>WCAG 2 contrast ratio (1..21).</summary>
        public static double Contrast(Rgb a,Rgb b)
        {
            double x=Luminance(a)+.05,y=Luminance(b)+.05;
            return x>y?x/y:y/x;
        }
    }
}
