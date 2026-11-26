using System.Globalization;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using TrainingAndAssessmentWebAPI.Models;

namespace TrainingAndAssessmentWebAPI.Services;

public sealed class EventReportWordService(IWebHostEnvironment environment)
{
    private string TemplatePath => Path.Combine(environment.ContentRootPath, "App_Data", "Event Report.docx");

    public async Task<byte[]> GenerateAsync(ReportTeamData data)
    {
        if (!File.Exists(TemplatePath))
            throw new InvalidOperationException("The Event Report.docx template is missing from the API App_Data folder.");

        using var output = new MemoryStream();
        await output.WriteAsync(await File.ReadAllBytesAsync(TemplatePath));
        output.Position = 0;
        using (var document = WordprocessingDocument.Open(output, true))
        {
            var main = document.MainDocumentPart ?? throw new InvalidOperationException("The report template is invalid.");
            var body = main.Document.Body ?? throw new InvalidOperationException("The report template is invalid.");
            foreach (var paragraph in body.Descendants<Paragraph>())
            {
                var text = TextOf(paragraph);
                if (text.Contains("DD/MM/YYYY", StringComparison.Ordinal))
                    SetParagraphText(paragraph, text.Replace("DD/MM/YYYY", DateTime.Now.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)));
            }

            var tables = body.Elements<Table>().ToList();
            if (tables.Count < 3) throw new InvalidOperationException("The Event Report.docx template is missing its expected report tables.");
            FillLabelValueTable(tables[0], new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["Name"] = data.EventName,
                ["Type"] = data.EventType,
                ["Category"] = data.Category,
                ["Dates"] = FormatDates(data.EventFrom, data.EventTo),
                ["Number of Days"] = FormatDays(data.EventFrom, data.EventTo),
                ["Approval Status"] = data.ApprovalStatus,
                ["Mentor"] = data.Mentor
            });
            FillMemberTable(tables[1], data.Members);
            FillLabelValueTable(tables[2], new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["Participation Status"] = data.ParticipationStatus,
                ["Prize Details if any"] = string.IsNullOrWhiteSpace(data.PrizeDetails) ? "N/A" : data.PrizeDetails,
                ["Certificates Uploaded to the Portal"] = data.CertificatesUploaded ? "Yes" : "No",
                ["Team and Event Photos Uploaded to the Portal"] = data.PhotosUploaded ? "Yes" : "No"
            });
            ApplyTimesNewRoman(body.Descendants<Paragraph>());
            foreach (var header in main.HeaderParts)
                if (header.Header is not null) ApplyTimesNewRoman(header.Header.Descendants<Paragraph>());
            foreach (var footer in main.FooterParts)
                if (footer.Footer is not null) ApplyTimesNewRoman(footer.Footer.Descendants<Paragraph>());

            var settingsPart = main.DocumentSettingsPart ?? main.AddNewPart<DocumentSettingsPart>();
            settingsPart.Settings ??= new Settings();
            settingsPart.Settings.RemoveAllChildren<DocumentProtection>();
            settingsPart.Settings.AppendChild(new DocumentProtection
            {
                Edit = DocumentProtectionValues.ReadOnly,
                Enforcement = true
            });
            settingsPart.Settings.Save();
            main.Document.Save();
        }
        return output.ToArray();
    }

    private static void FillLabelValueTable(Table table, IReadOnlyDictionary<string, string> values)
    {
        foreach (var row in table.Elements<TableRow>())
        {
            var cells = row.Elements<TableCell>().ToList();
            if (cells.Count < 2) continue;
            var label = Normalize(string.Concat(cells[0].Descendants<Text>().Select(t => t.Text)));
            if (values.TryGetValue(label, out var value)) SetCellText(cells[1], value);
        }
    }

    private static void FillMemberTable(Table table, IReadOnlyList<ReportMemberData> members)
    {
        var rows = table.Elements<TableRow>().ToList();
        if (rows.Count == 0) return;
        var header = (TableRow)rows[0].CloneNode(true);
        foreach (var row in rows.Skip(1)) row.Remove();
        foreach (var (member, index) in members.Select((member, index) => (member, index)))
        {
            var row = (TableRow)header.CloneNode(true);
            var cells = row.Elements<TableCell>().ToList();
            var values = new[] { index == 0 ? "Team Leader" : $"Member {index + 1}", member.Name, member.USN, member.Semester, member.Mobile };
            for (var i = 0; i < Math.Min(cells.Count, values.Length); i++) SetCellText(cells[i], values[i]);
            table.AppendChild(row);
        }
    }

    private static void SetCellText(TableCell cell, string value)
    {
        var cellProperties = cell.TableCellProperties?.CloneNode(true);
        var paragraphProperties = cell.Elements<Paragraph>().FirstOrDefault()?.ParagraphProperties?.CloneNode(true);
        cell.RemoveAllChildren();
        if (cellProperties is not null) cell.AppendChild(cellProperties);
        var paragraph = new Paragraph();
        if (paragraphProperties is not null) paragraph.AppendChild(paragraphProperties);
        paragraph.AppendChild(new Run(new Text(value ?? string.Empty) { Space = DocumentFormat.OpenXml.SpaceProcessingModeValues.Preserve }));
        cell.AppendChild(paragraph);
    }

    private static void SetParagraphText(Paragraph paragraph, string value)
    {
        var properties = paragraph.ParagraphProperties?.CloneNode(true);
        paragraph.RemoveAllChildren();
        if (properties is not null) paragraph.AppendChild(properties);
        paragraph.AppendChild(new Run(new Text(value ?? string.Empty) { Space = DocumentFormat.OpenXml.SpaceProcessingModeValues.Preserve }));
    }

    private static string TextOf(Paragraph paragraph) => string.Concat(paragraph.Descendants<Text>().Select(t => t.Text));
    private static void ApplyTimesNewRoman(IEnumerable<Paragraph> paragraphs)
    {
        foreach (var paragraph in paragraphs)
            foreach (var run in paragraph.Descendants<Run>())
            {
                var properties = run.RunProperties ?? run.PrependChild(new RunProperties());
                properties.RunFonts = new RunFonts { Ascii = "Times New Roman", HighAnsi = "Times New Roman", ComplexScript = "Times New Roman", EastAsia = "Times New Roman" };
            }
    }
    private static string Normalize(string value) => string.Join(" ", value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    private static string FormatDates(DateTime? from, DateTime? to) => from.HasValue && to.HasValue
        ? $"{from.Value.ToString("d/M/yyyy", CultureInfo.InvariantCulture)} - {to.Value.ToString("d/M/yyyy", CultureInfo.InvariantCulture)}"
        : "Not specified";
    private static string FormatDays(DateTime? from, DateTime? to) => from.HasValue && to.HasValue
        ? Math.Max(1, (to.Value.Date - from.Value.Date).Days + 1).ToString(CultureInfo.InvariantCulture)
        : "Not specified";
}
