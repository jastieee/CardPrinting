using NewtonCardPrinting.Helpers;
using NewtonCardPrinting.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.IO;
using System.Threading;
using ZMOTIFPRINTERLib;

namespace NewtonCardPrinting.Services
{
    public static class PrintService
    {
        public static void PrintCards(
            LayoutConfig layout,
            List<Dictionary<string, string>> dataRows,
            Action<int, int>? progressCallback = null,
            Action<string>? errorCallback = null)
        {
            Job? job = null;

            try
            {
                job = new Job();

                short alarm = job.Open(layout.Printer.PrinterName);

                if (alarm != 0)
                {
                    errorCallback?.Invoke("Printer alarm: " + job.Device.GetStatusMessageString(alarm));
                    return;
                }

                bool isDualSided = layout.Printer.Sides == PrintSides.DualSided;
                int copies = Math.Max(1, layout.Printer.CopiesPerRecord);
                int totalPrints = dataRows.Count * copies;
                int printedCount = 0;

                foreach (var row in dataRows)
                {
                    for (int c = 0; c < copies; c++)
                    {
                        byte[] frontBytes;
                        byte[]? backBytes = null;

                        using (Bitmap front = CardPreviewRenderer.RenderCard(
                            layout,
                            row,
                            CardSide.Front,
                            layout.CardWidthPx,
                            layout.CardHeightPx))
                        {
                            frontBytes = BitmapToBytes(front);
                        }

                        job.ClearGraphicsLayers();

                        job.BuildGraphicsLayers(
                            SideEnum.Front,
                            PrintTypeEnum.Color,
                            0,
                            0,
                            0,
                            -1,
                            GraphicTypeEnum.BMP,
                            frontBytes
                        );

                        if (isDualSided)
                        {
                            using (Bitmap back = CardPreviewRenderer.RenderCard(
                                layout,
                                row,
                                CardSide.Back,
                                layout.CardWidthPx,
                                layout.CardHeightPx))
                            {
                                backBytes = BitmapToBytes(back);
                            }

                            job.BuildGraphicsLayers(
                                SideEnum.Back,
                                PrintTypeEnum.Color,
                                0,
                                0,
                                0,
                                -1,
                                GraphicTypeEnum.BMP,
                                backBytes
                            );
                        }

                        int actionID = 0;
                        job.PrintGraphicsLayers(1, out actionID);

                        WaitForJob(job, actionID);

                        job.ClearGraphicsLayers();

                        printedCount++;
                        progressCallback?.Invoke(printedCount, totalPrints);
                    }
                }
            }
            catch (Exception ex)
            {
                errorCallback?.Invoke("ZMotif print error: " + ex.Message);
            }
            finally
            {
                try
                {
                    job?.Close();
                }
                catch { }
            }
        }

        private static byte[] BitmapToBytes(Bitmap bitmap)
        {
            using MemoryStream ms = new MemoryStream();
            bitmap.Save(ms, ImageFormat.Bmp);
            return ms.ToArray();
        }

        private static void WaitForJob(Job job, int actionID)
        {
            int loops = 180;

            while (loops > 0)
            {
                short alarm = job.GetJobStatus(
                    actionID,
                    out string uuidJob,
                    out string printingStatus,
                    out string cardPosition,
                    out int errorCode,
                    out int copiesCompleted,
                    out int copiesRequested,
                    out string magStatus,
                    out string contactStatus,
                    out string contactlessStatus
                );

                if (printingStatus == "done_ok" || printingStatus == "cleaning_up")
                    return;

                if (printingStatus.ToLower().Contains("error") ||
                    printingStatus.ToLower().Contains("cancelled"))
                {
                    throw new Exception("Print failed: " + printingStatus);
                }

                if (alarm != 0 && alarm != 4016)
                {
                    throw new Exception("Printer alarm: " + job.Device.GetStatusMessageString(alarm));
                }

                loops--;
                Thread.Sleep(1000);
            }

            throw new Exception("Print timeout.");
        }

        public static List<string> GetAllInstalledPrinters()
        {
            var printers = new List<string>();

            foreach (string printer in PrinterSettings.InstalledPrinters)
                printers.Add(printer);

            return printers;
        }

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
    }
}