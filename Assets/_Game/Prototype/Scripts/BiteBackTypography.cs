using UnityEngine;
using UnityEngine.UI;

namespace BiteBack.Prototype
{
    public static class BiteBackTypography
    {
        static Font medium, bold;
        public static Font Regular
        {
            get
            {
                if (medium == null) medium = Resources.Load<Font>("BiteBackFonts/BarlowSemiCondensed-Medium");
                return medium != null ? medium : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
        }

        public static void Apply(Text text, FontStyle style = FontStyle.Normal)
        {
            bool strong = style == FontStyle.Bold || style == FontStyle.BoldAndItalic;
            if (strong && bold == null) bold = Resources.Load<Font>("BiteBackFonts/BarlowSemiCondensed-Bold");
            text.font = strong && bold != null ? bold : Regular;
            // Use the real bold face, without Unity applying synthetic bold a second time.
            text.fontStyle = strong && bold != null ?
                (style == FontStyle.BoldAndItalic ? FontStyle.Italic : FontStyle.Normal) : style;
        }
    }
}
