using OfficeOpenXml;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace NewtonCardPrinting.Services
{
    public static class ExcelService
    {
        static ExcelService()
        {
            // ✅ FIXED (EPPlus 8+)
            ExcelPackage.License.SetNonCommercialPersonal("Newton Card Printing");
        }

        public static List<Dictionary<string, string>> LoadExcelData(string filePath)
        {
            var result = new List<Dictionary<string, string>>();

            if (!File.Exists(filePath))
                throw new FileNotFoundException("Excel file not found.", filePath);

            using var package = new ExcelPackage(new FileInfo(filePath));

            var sheet = package.Workbook.Worksheets[0];
            if (sheet == null || sheet.Dimension == null)
                throw new InvalidOperationException("The Excel file is empty or has no data.");

            int totalRows = sheet.Dimension.End.Row;
            int totalCols = sheet.Dimension.End.Column;

            var headers = new List<string>();

            for (int col = 1; col <= totalCols; col++)
            {
                string header = sheet.Cells[1, col].Text.Trim();
                headers.Add(string.IsNullOrEmpty(header) ? $"Column{col}" : header);
            }

            for (int row = 2; row <= totalRows; row++)
            {
                bool hasData = false;

                for (int col = 1; col <= totalCols; col++)
                {
                    if (!string.IsNullOrWhiteSpace(sheet.Cells[row, col].Text))
                    {
                        hasData = true;
                        break;
                    }
                }

                if (!hasData) continue;

                var rowDict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                for (int col = 1; col <= totalCols; col++)
                {
                    rowDict[headers[col - 1]] = sheet.Cells[row, col].Text.Trim();
                }

                result.Add(rowDict);
            }

            return result;
        }

        public static List<string> GetColumnHeaders(string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException("Excel file not found.", filePath);

            using var package = new ExcelPackage(new FileInfo(filePath));
            var sheet = package.Workbook.Worksheets[0];

            if (sheet == null || sheet.Dimension == null)
                return new List<string>();

            int totalCols = sheet.Dimension.End.Column;
            var headers = new List<string>();

            for (int col = 1; col <= totalCols; col++)
            {
                string header = sheet.Cells[1, col].Text.Trim();
                headers.Add(string.IsNullOrEmpty(header) ? $"Column{col}" : header);
            }

            return headers;
        }
    }
}