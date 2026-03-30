using OfficeOpenXml;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;

namespace NewtonCardPrinting.Services
{
    /// <summary>
    /// Reads Excel (.xlsx) files using EPPlus.
    /// Returns data as a list of rows, each row is a dictionary of { ColumnHeader -> CellValue }
    /// </summary>
    public static class ExcelService
    {
        static ExcelService()
        {
            // EPPlus 7+ requires license context for non-commercial use
            ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
        }

        /// <summary>
        /// Loads all rows from the first sheet of an Excel file.
        /// Row 1 is treated as the header row.
        /// </summary>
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

            // Read headers from row 1
            var headers = new List<string>();
            for (int col = 1; col <= totalCols; col++)
            {
                string header = sheet.Cells[1, col].Text.Trim();
                headers.Add(string.IsNullOrEmpty(header) ? $"Column{col}" : header);
            }

            // Read data rows starting from row 2
            for (int row = 2; row <= totalRows; row++)
            {
                // Skip completely empty rows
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

                var rowDict = new Dictionary<string, string>();
                for (int col = 1; col <= totalCols; col++)
                {
                    rowDict[headers[col - 1]] = sheet.Cells[row, col].Text.Trim();
                }
                result.Add(rowDict);
            }

            return result;
        }

        /// <summary>
        /// Returns only the column headers from the first sheet.
        /// Useful for mapping in AdminForm.
        /// </summary>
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