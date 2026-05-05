using System.Collections.Generic;

namespace NewtonCardPrinting.Models
{
    public enum CardOrientation
    {
        Landscape,
        Portrait
    }

    public class LayoutConfig
    {
        public string LayoutName { get; set; } = "Default Layout";
        public string BackgroundImagePath { get; set; } = "";
        public string BackgroundImagePathBack { get; set; } = "";

        // CR80 at 300 DPI. Keep these as the base LANDSCAPE size.
        // Portrait is handled by Orientation and automatically swaps display/print canvas.
        public int CardWidthPx { get; set; } = 1013;
        public int CardHeightPx { get; set; } = 638;
        public CardOrientation Orientation { get; set; } = CardOrientation.Landscape;

        public List<TextFieldConfig> TextFields { get; set; } = new();
        public PrinterConfig Printer { get; set; } = new();
    }
}
