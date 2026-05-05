using NewtonCardPrinting.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Text.RegularExpressions;

namespace NewtonCardPrinting.Helpers
{
    public static class CardPreviewRenderer
    {
        private static readonly Regex PlaceholderRegex = new Regex(@"\{([^{}]+)\}", RegexOptions.Compiled);

        public static Size GetCanvasSize(LayoutConfig layout)
        {
            int w = Math.Max(1, layout.CardWidthPx);
            int h = Math.Max(1, layout.CardHeightPx);
            return layout.Orientation == CardOrientation.Portrait ? new Size(h, w) : new Size(w, h);
        }

        public static Bitmap RenderCard(LayoutConfig layout, Dictionary<string, string> row, CardSide side, int outputWidth, int outputHeight)
        {
            Size canvasSize = GetCanvasSize(layout);
            int cardW = canvasSize.Width;
            int cardH = canvasSize.Height;

            using Bitmap canvas = new Bitmap(cardW, cardH, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(canvas))
            {
                g.Clear(Color.White);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

                DrawBackground(g, layout, side, cardW, cardH);

                foreach (var field in layout.TextFields)
                {
                    if (field.Side != side)
                        continue;

                    Rectangle rect = new Rectangle(field.X, field.Y, field.Width, field.Height);

                    // =========================
                    // 🖼 IMAGE FIELD
                    // =========================
                    if (field.FieldType.Equals("image", StringComparison.OrdinalIgnoreCase))
                    {
                        string imagePath = ReplacePlaceholders(field.TemplateText, row);

                        imagePath = imagePath.Trim().Trim('"');

                        if (!Path.IsPathRooted(imagePath))
                        {
                            imagePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, imagePath);
                        }

                        if (File.Exists(imagePath))
                        {
                            using Image img = Image.FromFile(imagePath);

                            g.DrawImage(img, rect);
                        }
                        else
                        {
                            using var pen = new Pen(Color.Gray, 1);
                            g.DrawRectangle(pen, rect);

                            using var imgFont = new Font("Segoe UI", 8);
                            using var sebrush = new SolidBrush(Color.Gray);

                            var sf = new StringFormat
                            {
                                Alignment = StringAlignment.Center,
                                LineAlignment = StringAlignment.Center
                            };

                            g.DrawString("Image not found\n" + imagePath, imgFont, sebrush, rect, sf);
                        }

                        continue;
                    }

                    // =========================
                    // 📝 TEXT FIELD
                    // =========================
                    string text = ReplacePlaceholders(field.TemplateText, row);

                    using Font font = new Font(
                        field.FontName,
                        field.FontSize,
                        (field.Bold ? FontStyle.Bold : 0) |
                        (field.Italic ? FontStyle.Italic : 0)
                    );

                    using Brush brush = new SolidBrush(ColorTranslator.FromHtml(field.FontColor));

                    StringFormat format = new StringFormat();

                    if (field.Align == "center")
                        format.Alignment = StringAlignment.Center;
                    else if (field.Align == "right")
                        format.Alignment = StringAlignment.Far;
                    else
                        format.Alignment = StringAlignment.Near;

                    format.LineAlignment = StringAlignment.Center;

                    g.DrawString(text, font, brush, rect, format);
                }
            }

            if (outputWidth == cardW && outputHeight == cardH)
                return (Bitmap)canvas.Clone();

            Bitmap scaled = new Bitmap(Math.Max(1, outputWidth), Math.Max(1, outputHeight), PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(scaled))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(canvas, new Rectangle(0, 0, scaled.Width, scaled.Height));
            }
            return scaled;
        }

        private static void DrawBackground(Graphics g, LayoutConfig layout, CardSide side, int cardW, int cardH)
        {
            string path = side == CardSide.Front ? layout.BackgroundImagePath : layout.BackgroundImagePathBack;
            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
            {
                using Image bg = Image.FromFile(path);
                g.DrawImage(bg, new Rectangle(0, 0, cardW, cardH));
            }
            else
            {
                using var br = new SolidBrush(Color.White);
                g.FillRectangle(br, 0, 0, cardW, cardH);
                using var pen = new Pen(Color.LightGray, 2);
                g.DrawRectangle(pen, 1, 1, cardW - 2, cardH - 2);
            }
        }

        private static void DrawField(Graphics g, TextFieldConfig field, Dictionary<string, string> row)
        {
            RectangleF rect = new RectangleF(field.X, field.Y, Math.Max(1, field.Width), Math.Max(1, field.Height));
            string type = (field.FieldType ?? "text").Trim().ToLowerInvariant();

            if (type == "box")
            {
                DrawBox(g, field, rect);
                return;
            }

            if (type == "image")
            {
                DrawImageField(g, field, row, rect);
                return;
            }

            DrawTextField(g, field, row, rect);
        }

        private static void DrawBox(Graphics g, TextFieldConfig field, RectangleF rect)
        {
            Color fill = ParseColor(field.FillColor, Color.Transparent);
            if (fill.A > 0)
            {
                using var br = new SolidBrush(fill);
                g.FillRectangle(br, rect);
            }
            if (field.BorderWidth > 0)
            {
                using var pen = new Pen(ParseColor(field.StrokeColor, Color.Black), field.BorderWidth);
                g.DrawRectangle(pen, rect.X, rect.Y, rect.Width, rect.Height);
            }
        }

        private static void DrawImageField(Graphics g, TextFieldConfig field, Dictionary<string, string> row, RectangleF rect)
        {
            string imagePath = ResolveFieldText(field, row);
            if (!string.IsNullOrWhiteSpace(imagePath) && File.Exists(imagePath))
            {
                using Image img = Image.FromFile(imagePath);
                g.DrawImage(img, rect);
            }
            else
            {
                using var br = new SolidBrush(Color.FromArgb(245, 245, 245));
                using var pen = new Pen(Color.Silver, 1);
                g.FillRectangle(br, rect);
                g.DrawRectangle(pen, rect.X, rect.Y, rect.Width, rect.Height);
                using var font = new Font("Segoe UI", 8f, FontStyle.Italic);
                using var brush = new SolidBrush(Color.Gray);
                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("Image\n" + (field.TemplateText ?? ""), font, brush, rect, sf);
            }

            if (field.BorderWidth > 0)
            {
                using var pen = new Pen(ParseColor(field.StrokeColor, Color.Black), field.BorderWidth);
                g.DrawRectangle(pen, rect.X, rect.Y, rect.Width, rect.Height);
            }
        }

        private static void DrawTextField(Graphics g, TextFieldConfig field, Dictionary<string, string> row, RectangleF rect)
        {
            string text = ResolveFieldText(field, row);

            FontStyle style = FontStyle.Regular;
            if (field.Bold) style |= FontStyle.Bold;
            if (field.Italic) style |= FontStyle.Italic;

            using var smallFont = new Font(string.IsNullOrWhiteSpace(field.FontName) ? "Arial" : field.FontName, Math.Max(1, field.FontSize), style, GraphicsUnit.Point);
            using var brush = new SolidBrush(ParseColor(field.FontColor, Color.Black));
            using var sf = new StringFormat
            {
                Alignment = field.Align?.ToLowerInvariant() switch
                {
                    "center" => StringAlignment.Center,
                    "right" => StringAlignment.Far,
                    _ => StringAlignment.Near
                },
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter
            };

            g.DrawString(text, smallFont, brush, rect, sf);
        }

        public static string ResolveFieldText(TextFieldConfig field, Dictionary<string, string> row)
        {
            string template = field.TemplateText;
            if (string.IsNullOrWhiteSpace(template) && !string.IsNullOrWhiteSpace(field.ExcelColumnHeader))
                template = "{" + field.ExcelColumnHeader + "}";
            return ReplacePlaceholders(template, row);
        }

        public static string ReplacePlaceholders(string template, Dictionary<string, string> row)
        {
            if (string.IsNullOrEmpty(template)) return "";
            if (row == null) return template;

            return PlaceholderRegex.Replace(template, match =>
            {
                string key = match.Groups[1].Value.Trim();
                foreach (var item in row)
                    if (string.Equals(item.Key.Trim(), key, StringComparison.OrdinalIgnoreCase))
                        return item.Value ?? "";
                return match.Value;
            });
        }

        public static Color ParseColor(string value, Color fallback)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(value)) return fallback;
                return ColorTranslator.FromHtml(value.Trim());
            }
            catch { return fallback; }
        }
    }
}
