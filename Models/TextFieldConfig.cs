namespace NewtonCardPrinting.Models
{
    public class TextFieldConfig
    {
        // Label shown in admin (e.g. "Full Name", "Employee ID")
        public string FieldLabel { get; set; } = "";

        // The Excel column header this field maps to (e.g. "Column A", "NAME")
        public string ExcelColumnHeader { get; set; } = "";

        // Position on the card (in pixels, relative to card top-left)
        public int X { get; set; } = 0;
        public int Y { get; set; } = 0;

        // Text appearance
        public string FontName { get; set; } = "Arial";
        public float FontSize { get; set; } = 12f;
        public bool Bold { get; set; } = false;
        public bool Italic { get; set; } = false;
        public string FontColor { get; set; } = "#000000";  // hex color

        // Which side of the card (for dual-sided)
        public CardSide Side { get; set; } = CardSide.Front;

        // Max width before text wraps (0 = no wrap)
        public int MaxWidth { get; set; } = 0;
    }

    public enum CardSide
    {
        Front,
        Back
    }
}