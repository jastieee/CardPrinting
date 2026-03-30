using NewtonCardPrinting.Helpers;
using NewtonCardPrinting.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using ZMOTIFPRINTERLib;
using ZMTGraphics;

namespace NewtonCardPrinting.Services
{
    /// <summary>
    /// Handles sending card print jobs to the Zebra printer.
    ///
    /// CURRENT IMPLEMENTATION: Uses System.Drawing.Printing as a working placeholder.
    /// This lets you preview and test the full workflow without ZMotif wired up yet.
    ///
    /// TO ENABLE ZMOTIF: Uncomment the ZMotif region below and comment out
    /// the placeholder region. You must add the ZMotif DLLs to /lib first.
    /// </summary>
    public static class PrintService
    {
        // Holds data during the print document callback
        private static List<Dictionary<string, string>>? _pendingRows;
        private static LayoutConfig? _pendingLayout;
        private static int _currentRowIndex;

        /// <summary>
        /// Returns all Zebra-compatible printers installed on this Windows machine.
        /// Filters by printer names containing "Zebra" or "ZXP" or "ZC".
        /// </summary>
        public static List<string> GetInstalledZebraPrinters()
        {
            var printers = new List<string>();
            foreach (string printer in PrinterSettings.InstalledPrinters)
            {
                string p = printer.ToUpperInvariant();
                if (p.Contains("ZEBRA") || p.Contains("ZXP") || p.Contains("ZC") || p.Contains("ZD"))
                    printers.Add(printer);
            }
            return printers;
        }

        /// <summary>
        /// Returns ALL installed printers (useful for admin setup when Zebra isn't detected by name).
        /// </summary>
        public static List<string> GetAllInstalledPrinters()
        {
            var printers = new List<string>();
            foreach (string printer in PrinterSettings.InstalledPrinters)
                printers.Add(printer);
            return printers;
        }

        // ─────────────────────────────────────────────────────────────────────────
        // PLACEHOLDER IMPLEMENTATION (System.Drawing.Printing)
        // Works for single-sided. Replace with ZMotif for full dual-sided support.
        // ─────────────────────────────────────────────────────────────────────────
        #region Placeholder Print

        public static void PrintCards(
            LayoutConfig layout,
            List<Dictionary<string, string>> dataRows,
            Action<int, int>? progressCallback = null,
            Action<string>? errorCallback = null)
        {
            _pendingLayout = layout;
            _pendingRows = dataRows;
            _currentRowIndex = 0;

            var printDoc = new PrintDocument();
            printDoc.PrinterSettings.PrinterName = layout.Printer.PrinterName;

            if (!printDoc.PrinterSettings.IsValid)
            {
                errorCallback?.Invoke($"Printer '{layout.Printer.PrinterName}' not found or unavailable.");
                return;
            }

            // Set duplex for dual-sided
            if (layout.Printer.Sides == PrintSides.DualSided)
                printDoc.PrinterSettings.Duplex = Duplex.Default;

            printDoc.PrintPage += (sender, e) =>
            {
                if (_pendingRows == null || _pendingLayout == null) return;
                if (_currentRowIndex >= _pendingRows.Count)
                {
                    e.HasMorePages = false;
                    return;
                }

                var row = _pendingRows[_currentRowIndex];

                // Render front
                using var frontBitmap = CardPreviewRenderer.RenderCard(
                    _pendingLayout, row, CardSide.Front,
                    (int)e.PageBounds.Width, (int)e.PageBounds.Height);

                e.Graphics!.DrawImage(frontBitmap, e.PageBounds);

                progressCallback?.Invoke(_currentRowIndex + 1, _pendingRows.Count);
                _currentRowIndex++;
                e.HasMorePages = _currentRowIndex < _pendingRows.Count;
            };

            try
            {
                printDoc.Print();
            }
            catch (Exception ex)
            {
                errorCallback?.Invoke($"Print error: {ex.Message}");
            }
        }

        #endregion

        // ─────────────────────────────────────────────────────────────────────────
        // ZMOTIF IMPLEMENTATION
        // Uncomment this region and add ZMotif DLLs to /lib to enable full
        // dual-sided Zebra card printing.
        // ─────────────────────────────────────────────────────────────────────────
        #region ZMotif Print (commented out until DLLs are referenced)

        /*
        public static void PrintCardsZMotif(
            LayoutConfig layout,
            List<Dictionary<string, string>> dataRows,
            Action<int, int>? progressCallback = null,
            Action<string>? errorCallback = null)
        {
            bool isDual = layout.Printer.Sides == PrintSides.DualSided;

            foreach (var (row, index) in dataRows.Select((r, i) => (r, i)))
            {
                // Render front bitmap at full 300 DPI card size
                using Bitmap front = CardPreviewRenderer.RenderCard(
                    layout, row, CardSide.Front,
                    layout.CardWidthPx, layout.CardHeightPx);

                // Open printer connection
                int hPrinter = 0;
                int result = ZBRGdi.ZBRGDIInitPrinter(ref hPrinter, layout.Printer.PrinterName, "");
                if (result != 0)
                {
                    errorCallback?.Invoke($"Cannot open printer: {layout.Printer.PrinterName}");
                    return;
                }

                try
                {
                    // Send front side
                    ZBRGdi.ZBRGDIPrintBitmap(hPrinter, front.GetHbitmap(), isDual ? 1 : 0);

                    if (isDual)
                    {
                        using Bitmap back = CardPreviewRenderer.RenderCard(
                            layout, row, CardSide.Back,
                            layout.CardWidthPx, layout.CardHeightPx);

                        ZBRGdi.ZBRGDIPrintBitmap(hPrinter, back.GetHbitmap(), 2);
                    }

                    ZBRGdi.ZBRGDIPrint(hPrinter);
                    progressCallback?.Invoke(index + 1, dataRows.Count);
                }
                finally
                {
                    ZBRGdi.ZBRGDIClosePrinter(hPrinter);
                }
            }
        }
        */

        #endregion
    }
}