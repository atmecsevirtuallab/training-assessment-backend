using System.Globalization;
using System.Text;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using System.Diagnostics;
using TrainingAndAssessmentWebAPI.Models;

namespace TrainingAndAssessmentWebAPI.Services;

public sealed class EventReportPdfService(IWebHostEnvironment environment)
{
    private string TemplatePath => Path.Combine(environment.ContentRootPath, "App_Data", "Event Report.docx");

    public async Task<byte[]> GenerateAsync(ReportTeamData data)
    {
        if (!File.Exists(TemplatePath))
            throw new InvalidOperationException("The Event Report.docx template is missing from the API App_Data folder.");

        var bytes = await File.ReadAllBytesAsync(TemplatePath);
        using var stream = new MemoryStream();
        await stream.WriteAsync(bytes);
        stream.Position = 0;
        using (var doc = WordprocessingDocument.Open(stream, true))
        {
            var body = doc.MainDocumentPart?.Document?.Body ?? throw new InvalidOperationException("The Event Report.docx template is invalid.");
            var paragraphs = body.Descendants<Paragraph>().ToList();
            var replacements = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["DD/MM/YYYY"] = DateTime.Now.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                ["Name"] = data.EventName,
                ["Type"] = data.EventType,
                ["Category"] = data.Category,
                ["Dates"] = FormatDates(data.EventFrom, data.EventTo),
                ["Number of Days"] = FormatDays(data.EventFrom, data.EventTo),
                ["Approval Status"] = data.ApprovalStatus,
                ["Mentor"] = data.Mentor,
                ["Participation Status"] = data.ParticipationStatus,
                ["Prize Details if any"] = string.IsNullOrWhiteSpace(data.PrizeDetails) ? "N/A" : data.PrizeDetails,
                ["Yes/No"] = data.CertificatesUploaded ? "Yes" : "No"
            };

            foreach (var paragraph in paragraphs)
            {
                var original = string.Concat(paragraph.Descendants<Text>().Select(t => t.Text));
                var normalized = Normalize(original);
                if (replacements.TryGetValue(normalized, out var value))
                {
                    ReplaceParagraphText(paragraph, value);
                    continue;
                }
                if (normalized == "Team Details")
                {
                    var table = paragraph.Parent as Table;
                    if (table is not null) PopulateTeamTable(table, data.Members);
                }
                if (normalized == "Certificates Uploaded to the Portal")
                    ReplaceParagraphText(paragraph, $"Certificates Uploaded to the Portal: {(data.CertificatesUploaded ? "Yes" : "No")}");
                else if (normalized == "Team and Event Photos Uploaded to the Portal")
                    ReplaceParagraphText(paragraph, $"Team and Event Photos Uploaded to the Portal: {(data.PhotosUploaded ? "Yes" : "No")}");
            }
            doc.MainDocumentPart!.Document.Save();
        }

        var html = DocxToHtml(stream.ToArray());
        var htmlPath = Path.Combine(Path.GetTempPath(), $"event-report-{Guid.NewGuid():N}.html");
        var pdfPath = Path.ChangeExtension(htmlPath, ".pdf");
        await File.WriteAllTextAsync(htmlPath, html, Encoding.UTF8);
        try
        {
            var chrome = FindChrome();
            using var process = Process.Start(new ProcessStartInfo(chrome)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                ArgumentList = { "--headless=new", "--disable-gpu", "--no-pdf-header-footer", "--no-first-run", "--no-default-browser-check", "--print-to-pdf=" + pdfPath, new Uri(htmlPath).AbsoluteUri }
            }) ?? throw new InvalidOperationException("Could not start the PDF renderer.");
            await process.WaitForExitAsync();
            if (process.ExitCode != 0 || !File.Exists(pdfPath)) throw new InvalidOperationException("The PDF renderer could not create the event report. Install Google Chrome on the API host.");
            return await File.ReadAllBytesAsync(pdfPath);
        }
        finally
        {
            if (File.Exists(htmlPath)) File.Delete(htmlPath);
            if (File.Exists(pdfPath)) File.Delete(pdfPath);
        }
    }

    private static string FindChrome()
    {
        var candidates = new[]
        {
            Environment.GetEnvironmentVariable("CHROME_PATH"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Google", "Chrome", "Application", "chrome.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Google", "Chrome", "Application", "chrome.exe"),
            "/usr/bin/google-chrome", "/usr/bin/chromium", "/usr/bin/chromium-browser"
        };
        return candidates.FirstOrDefault(path => !string.IsNullOrWhiteSpace(path) && File.Exists(path))
            ?? throw new InvalidOperationException("A headless Chrome/Chromium installation is required to generate the PDF report.");
    }

    private static string Normalize(string value) => string.Join(" ", value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    private static void ReplaceParagraphText(Paragraph paragraph, string value)
    {
        var first = paragraph.Descendants<Text>().FirstOrDefault();
        if (first is null) { paragraph.AppendChild(new Run(new Text(value))); return; }
        first.Text = value;
        foreach (var extra in paragraph.Descendants<Text>().Skip(1)) extra.Text = "";
    }
    private static void PopulateTeamTable(Table table, IReadOnlyList<ReportMemberData> members)
    {
        var rows = table.Elements<TableRow>().ToList();
        if (rows.Count == 0) return;
        var header = rows[0].CloneNode(true);
        foreach (var row in rows.Skip(1)) row.Remove();
        for (var i = 0; i < members.Count; i++)
        {
            var row = (TableRow)header.CloneNode(true);
            var values = new[] { i == 0 ? "Team Leader" : $"Member {i + 1}", members[i].Name, members[i].USN, members[i].Semester, members[i].Mobile };
            var cells = row.Elements<TableCell>().ToList();
            for (var cellIndex = 0; cellIndex < Math.Min(cells.Count, values.Length); cellIndex++)
                ReplaceParagraphText(cells[cellIndex].GetFirstChild<Paragraph>() ?? cells[cellIndex].AppendChild(new Paragraph()), values[cellIndex]);
            table.AppendChild(row);
        }
    }
    private static string FormatDates(DateTime? from, DateTime? to) => from.HasValue && to.HasValue
        ? from.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) + " - " + to.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
        : "Not specified";
    private static string FormatDays(DateTime? from, DateTime? to) => from.HasValue && to.HasValue
        ? Math.Max(1, (to.Value.Date - from.Value.Date).Days + 1).ToString(CultureInfo.InvariantCulture)
        : "Not specified";

    private static string DocxToHtml(byte[] docx)
    {
        // The template is converted to a compact HTML rendering after reading its table/text layout.
        using var memory = new MemoryStream(docx);
        using var doc = WordprocessingDocument.Open(memory, false);
        var body = doc.MainDocumentPart!.Document.Body!;
        var html = new StringBuilder("<!doctype html><html><head><meta charset='utf-8'><style>body{font:11pt Arial,sans-serif;color:#111}p{margin:5px 0}table{border-collapse:collapse;width:100%;margin:6px 0}td,th{border:1px solid #555;padding:5px;vertical-align:top}h1,h2,h3{text-align:center;margin:5px 0}</style></head><body>");
        foreach (var child in body.ChildElements)
        {
            if (child is Paragraph p)
            {
                var text = string.Concat(p.Descendants<Text>().Select(t => t.Text));
                if (!string.IsNullOrWhiteSpace(text)) html.Append("<p>").Append(System.Net.WebUtility.HtmlEncode(text)).Append("</p>");
            }
            else if (child is Table table)
            {
                html.Append("<table>");
                foreach (var row in table.Elements<TableRow>())
                {
                    html.Append("<tr>");
                    foreach (var cell in row.Elements<TableCell>())
                    {
                        html.Append("<td>").Append(System.Net.WebUtility.HtmlEncode(string.Join(" ", cell.Descendants<Text>().Select(t => t.Text)))).Append("</td>");
                    }
                    html.Append("</tr>");
                }
                html.Append("</table>");
            }
        }
        return html.Append("</body></html>").ToString();
    }
}
