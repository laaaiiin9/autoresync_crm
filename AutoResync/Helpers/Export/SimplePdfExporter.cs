using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace AutoResync.Helpers.Export
{
    /// <summary>
    /// Zero-dependency PDF 1.4 exporter for AutoResync tabular reports.
    /// Produces standards-compliant, multi-page landscape PDF documents readable in any PDF viewer.
    /// </summary>
    public static class SimplePdfExporter
    {
        public static void ExportReport(
            string filePath,
            string title,
            string subtitle,
            string summaryLine,
            List<string> columns,
            List<List<string>> rows)
        {
            if (columns == null) columns = new List<string>();
            if (rows == null) rows = new List<List<string>>();

            // Landscape Letter: 792 x 612 pt
            const int pageWidth = 792;
            const int pageHeight = 612;
            const int marginX = 36;
            const int rowsPerPage = 32;

            var pageStreams = new List<string>();
            int totalRows = rows.Count;
            int totalPages = Math.Max(1, (int)Math.Ceiling(totalRows / (double)rowsPerPage));

            int usableChars = 112;
            int colCount = Math.Max(1, columns.Count);
            int colWidth = Math.Max(8, usableChars / colCount);

            for (int p = 0; p < totalPages; p++)
            {
                var sb = new StringBuilder();

                // Header banner
                sb.AppendLine("BT");
                sb.AppendLine("/F2 15 Tf");
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "1 0 0 1 {0} {1} Tm", marginX, pageHeight - 40));
                sb.AppendLine("(" + EscapePdfText("AutoResync - " + (title ?? "Report")) + ") Tj");

                sb.AppendLine("/F1 9 Tf");
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "1 0 0 1 {0} {1} Tm", marginX, pageHeight - 56));
                sb.AppendLine("(" + EscapePdfText(subtitle ?? string.Empty) + ") Tj");

                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "1 0 0 1 {0} {1} Tm", marginX, pageHeight - 70));
                sb.AppendLine("(" + EscapePdfText("Generated: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "   |   " + (summaryLine ?? string.Empty)) + ") Tj");
                sb.AppendLine("ET");

                // Horizontal divider
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "0.75 w {0} {1} m {2} {1} l S", marginX, pageHeight - 78, pageWidth - marginX));

                // Table header + rows in Courier monospace for clean alignment
                int y = pageHeight - 96;
                sb.AppendLine("BT");
                sb.AppendLine("/F3 8.5 Tf");

                string headerLine = FormatFixedRow(columns, colWidth);
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "1 0 0 1 {0} {1} Tm", marginX, y));
                sb.AppendLine("(" + EscapePdfText(headerLine) + ") Tj");
                y -= 14;

                string sepLine = new string('-', Math.Min(usableChars + 4, headerLine.Length));
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "1 0 0 1 {0} {1} Tm", marginX, y));
                sb.AppendLine("(" + EscapePdfText(sepLine) + ") Tj");
                y -= 14;

                int startRow = p * rowsPerPage;
                int endRow = Math.Min(totalRows, startRow + rowsPerPage);

                if (totalRows == 0)
                {
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "1 0 0 1 {0} {1} Tm", marginX, y));
                    sb.AppendLine("(No records found for the selected filters.) Tj");
                }
                else
                {
                    for (int r = startRow; r < endRow; r++)
                    {
                        string rowLine = FormatFixedRow(rows[r], colWidth);
                        sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "1 0 0 1 {0} {1} Tm", marginX, y));
                        sb.AppendLine("(" + EscapePdfText(rowLine) + ") Tj");
                        y -= 14;
                    }
                }

                // Footer page number
                sb.AppendLine("/F1 8 Tf");
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "1 0 0 1 {0} 22 Tm", marginX));
                sb.AppendLine("(" + EscapePdfText(string.Format("AutoResync Automotive Repair CRM   -   Page {0} of {1}", p + 1, totalPages)) + ") Tj");
                sb.AppendLine("ET");

                pageStreams.Add(sb.ToString());
            }

            WritePdfFile(filePath, pageWidth, pageHeight, pageStreams);
        }

        private static string FormatFixedRow(List<string> values, int colWidth)
        {
            var parts = new List<string>();
            foreach (string raw in values ?? new List<string>())
            {
                string clean = SanitizeAscii(raw ?? string.Empty).Replace("\r", " ").Replace("\n", " ").Trim();
                int maxLen = Math.Max(3, colWidth - 2);
                if (clean.Length > maxLen)
                {
                    clean = clean.Substring(0, maxLen - 2) + "..";
                }
                parts.Add(clean.PadRight(colWidth));
            }
            return string.Join(" ", parts);
        }

        private static string SanitizeAscii(string input)
        {
            // Replace peso sign with PHP for standard PDF WinAnsi compatibility
            string text = input.Replace("\u20B1", "PHP ").Replace("-", "-").Replace("-", "-").Replace("\u2605", "*");
            var sb = new StringBuilder(text.Length);
            foreach (char ch in text)
            {
                sb.Append(ch >= 32 && ch <= 126 ? ch : ' ');
            }
            return sb.ToString();
        }

        private static string EscapePdfText(string text)
        {
            return SanitizeAscii(text)
                .Replace("\\", "\\\\")
                .Replace("(", "\\(")
                .Replace(")", "\\)");
        }

        private static void WritePdfFile(string filePath, int width, int height, List<string> pageStreams)
        {
            // Object numbering:
            // 1: Catalog, 2: Pages, 3: F1 Helvetica, 4: F2 Helvetica-Bold, 5: F3 Courier
            // For each page i: (6 + i*2) = Page object, (7 + i*2) = Content stream object
            var objects = new List<string>();
            objects.Add("<< /Type /Catalog /Pages 2 0 R >>");

            var kids = new StringBuilder();
            for (int i = 0; i < pageStreams.Count; i++)
            {
                kids.Append((6 + i * 2) + " 0 R ");
            }
            objects.Add(string.Format("<< /Type /Pages /Kids [ {0}] /Count {1} >>", kids, pageStreams.Count));
            objects.Add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>");
            objects.Add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>");
            objects.Add("<< /Type /Font /Subtype /Type1 /BaseFont /Courier >>");

            for (int i = 0; i < pageStreams.Count; i++)
            {
                int contentObjNum = 7 + i * 2;
                objects.Add(string.Format(
                    CultureInfo.InvariantCulture,
                    "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {0} {1}] /Resources << /Font << /F1 3 0 R /F2 4 0 R /F3 5 0 R >> >> /Contents {2} 0 R >>",
                    width, height, contentObjNum));

                string stream = pageStreams[i];
                byte[] streamBytes = Encoding.ASCII.GetBytes(stream);
                objects.Add(string.Format(
                    CultureInfo.InvariantCulture,
                    "<< /Length {0} >>\nstream\n{1}endstream",
                    streamBytes.Length, stream));
            }

            using (var ms = new MemoryStream())
            using (var writer = new StreamWriter(ms, Encoding.ASCII))
            {
                writer.NewLine = "\n";
                writer.WriteLine("%PDF-1.4");
                writer.Flush();

                var offsets = new List<long> { 0 };
                for (int i = 0; i < objects.Count; i++)
                {
                    offsets.Add(ms.Position);
                    writer.WriteLine((i + 1) + " 0 obj");
                    writer.WriteLine(objects[i]);
                    writer.WriteLine("endobj");
                    writer.Flush();
                }

                long xrefPos = ms.Position;
                writer.WriteLine("xref");
                writer.WriteLine("0 " + (objects.Count + 1));
                writer.WriteLine("0000000000 65535 f ");
                for (int i = 1; i < offsets.Count; i++)
                {
                    writer.WriteLine(offsets[i].ToString("D10", CultureInfo.InvariantCulture) + " 00000 n ");
                }

                writer.WriteLine("trailer");
                writer.WriteLine("<< /Size " + (objects.Count + 1) + " /Root 1 0 R >>");
                writer.WriteLine("startxref");
                writer.WriteLine(xrefPos.ToString(CultureInfo.InvariantCulture));
                writer.WriteLine("%%EOF");
                writer.Flush();

                File.WriteAllBytes(filePath, ms.ToArray());
            }
        }
    }
}
