using System.Collections.Generic;

namespace NewtonCardPrinting.Models
{
    public class LayoutConfig
    {
        public string LayoutName { get; set; } = "Default Layout";
        public string BackgroundImagePath { get; set; } = "";
        public string BackgroundImagePathBack { get; set; } = "";  // for dual sided

        // Card dimensions in pixels at 300 DPI (CR80 standard = 3.375" x 2.125")
        public int CardWidthPx { get; set; } = 1013;
        public int CardHeightPx { get; set; } = 638;

        public List<TextFieldConfig> TextFields { get; set; } = new();
        public PrinterConfig Printer { get; set; } = new();
    }
}