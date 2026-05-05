namespace NewtonCardPrinting.Models
{
    public enum CardSide
    {
        Front,
        Back
    }

    public class TextFieldConfig
    {
        // Admin display name, example: Full Name, Employee ID, Photo
        public string FieldLabel { get; set; } = "";

        // text, image, box
        public string FieldType { get; set; } = "text";

        // Backward-compatible column mapping.
        public string ExcelColumnHeader { get; set; } = "";

        // CardStudio / BarTender style value.
        // Examples: {Name}, ID No: {EmployeeNo}, {PhotoPath}
        public string TemplateText { get; set; } = "";

        // Design coordinates in real card pixels.
        public int X { get; set; } = 0;
        public int Y { get; set; } = 0;
        public int Width { get; set; } = 250;
        public int Height { get; set; } = 40;

        public string FontName { get; set; } = "Arial";
        public float FontSize { get; set; } = 12f;
        public bool Bold { get; set; } = false;
        public bool Italic { get; set; } = false;
        public string FontColor { get; set; } = "#000000";

        // left, center, right
        public string Align { get; set; } = "left";

        public CardSide Side { get; set; } = CardSide.Front;
        public bool Locked { get; set; } = false;

        // For box/image field decoration
        public string FillColor { get; set; } = "#00FFFFFF";
        public string StrokeColor { get; set; } = "#000000";
        public int BorderWidth { get; set; } = 0;

        // Backward compatibility with old grid column.
        public int MaxWidth
        {
            get => Width;
            set => Width = value <= 0 ? Width : value;
        }
    }
}
