using NewtonCardPrinting.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using NewtonCardPrinting.Models;

namespace NewtonCardPrinting.Helpers
{
    /// <summary>
    /// Renders a card side (front or back) as a Bitmap.
    /// Used for the preview panel in MainForm and for sending to the printer.
    /// </summary>
    public static class CardPreviewRenderer
    {
        /// <summary>
        /// Renders one side of a card given a layout config and one data row.
        /// </summary>
        public static Bitmap RenderCard(
            LayoutConfig layout,
            Dictionary<string, string> dataRow,
            CardSide side,
            int renderWidth = 0,
            int renderHeight = 0)
        {
            // Use card dimensions from config unless overridden for preview scaling
            int w = renderWidth > 0 ? renderWidth : layout.CardWidthPx;
            int h = renderHeight > 0 ? renderHeight : layout.CardHeightPx;

            float scaleX = (float)w / layout.CardWidthPx;
            float scaleY = (float)h / layout.CardHeightPx;

            var bitmap = new Bitmap(w, h, PixelFormat.Format32bppArgb);

            using var g = Graphics.FromImage(bitmap);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // 1. Draw background
            string bgPath = side == CardSide.Front
                ? layout.BackgroundImagePath
                : layout.BackgroundImagePathBack;

            if (!string.IsNullOrEmpty(bgPath) && File.Exists(bgPath))
            {
                using var bg = Image.FromFile(bgPath);
                g.DrawImage(bg, 0, 0, w, h);
            }
            else
            {
                // Fallback: white card with light gray border
                g.FillRectangle(Brushes.White, 0, 0, w, h);
                g.DrawRectangle(new Pen(Color.LightGray, 2), 1, 1, w - 2, h - 2);
            }

            // 2. Draw text fields for this side
            foreach (var field in layout.TextFields)
            {
                if (field.Side != side) continue;

                // Resolve the value from the data row
                string value = "";
                if (!string.IsNullOrEmpty(field.ExcelColumnHeader)
                    && dataRow.TryGetValue(field.ExcelColumnHeader, out string? mapped))
                {
                    value = mapped ?? "";
                }

                if (string.IsNullOrEmpty(value)) continue;

                // Build font
                var fontStyle = FontStyle.Regular;
                if (field.Bold) fontStyle |= FontStyle.Bold;
                if (field.Italic) fontStyle |= FontStyle.Italic;

                float scaledSize = field.FontSize * scaleY;
                using var font = new Font(field.FontName, Math.Max(scaledSize, 6f), fontStyle, GraphicsUnit.Pixel);

                // Parse color
                Color textColor = Color.Black;
                try { textColor = ColorTranslator.FromHtml(field.FontColor); }
                catch { /* default to black */ }

                using var brush = new SolidBrush(textColor);

                float scaledX = field.X * scaleX;
                float scaledY = field.Y * scaleY;

                if (field.MaxWidth > 0)
                {
                    float scaledMaxWidth = field.MaxWidth * scaleX;
                    var rect = new RectangleF(scaledX, scaledY, scaledMaxWidth, h - scaledY);
                    g.DrawString(value, font, brush, rect);
                }
                else
                {
                    g.DrawString(value, font, brush, scaledX, scaledY);
                }
            }

            return bitmap;
        }
    }
}