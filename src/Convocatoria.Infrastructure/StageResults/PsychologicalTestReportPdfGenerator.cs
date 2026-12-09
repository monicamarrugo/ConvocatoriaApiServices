using Convocatoria.Application.StageResults;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Fonts;

namespace Convocatoria.Infrastructure.StageResults;

internal sealed record PsychologicalTestReportRow(
    string RegistrationCode,
    string Identification,
    string ApplicantName,
    string Faculty,
    string Program,
    string ProfileCode,
    string Decision);

internal sealed record PsychologicalTestReportData(
    string CallName,
    string Scope,
    DateTime GeneratedAt,
    IReadOnlyCollection<PsychologicalTestReportRow> Rows,
    string InstitutionalLogoPath);

internal static class PsychologicalTestReportPdfGenerator
{
    static PsychologicalTestReportPdfGenerator()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(
                "La generación de reportes está configurada para ejecutarse en Windows/IIS.");
        }

        GlobalFontSettings.UseWindowsFontsUnderWindows = true;
    }

    public static byte[] Generate(PsychologicalTestReportData data)
    {
        var document = new Document();
        document.Info.Title = "Resultados de prueba psicológica";
        document.Info.Subject = data.CallName;

        var normal = document.Styles[StyleNames.Normal]!;
        normal.Font.Name = "Arial";
        normal.Font.Size = 8;

        var section = document.AddSection();
        section.PageSetup.PageFormat = PageFormat.Letter;
        section.PageSetup.Orientation = Orientation.Landscape;
        section.PageSetup.TopMargin = Unit.FromCentimeter(2.8);
        section.PageSetup.BottomMargin = Unit.FromCentimeter(1.4);
        section.PageSetup.LeftMargin = Unit.FromCentimeter(1.2);
        section.PageSetup.RightMargin = Unit.FromCentimeter(1.2);
        section.PageSetup.HeaderDistance = Unit.FromCentimeter(0.4);
        section.PageSetup.FooterDistance = Unit.FromCentimeter(0.5);

        AddHeader(section, data.InstitutionalLogoPath);
        AddFooter(section);
        AddTitle(section, data);
        AddResultsTable(section, data.Rows);

        var renderer = new PdfDocumentRenderer { Document = document };
        renderer.PdfDocument.ViewerPreferences.FitWindow = true;
        renderer.RenderDocument();
        using var output = new MemoryStream();
        renderer.PdfDocument.Save(output, closeStream: false);
        return output.ToArray();
    }

    private static void AddHeader(Section section, string logoPath)
    {
        var paragraph = section.Headers.Primary.AddParagraph();
        paragraph.Format.Alignment = ParagraphAlignment.Center;
        var logo = paragraph.AddImage(logoPath);
        logo.LockAspectRatio = true;
        logo.Width = Unit.FromCentimeter(3.8);
    }

    private static void AddFooter(Section section)
    {
        var footer = section.Footers.Primary.AddParagraph();
        footer.Format.Alignment = ParagraphAlignment.Center;
        footer.Format.Font.Size = 8;
        footer.AddText("Página ");
        footer.AddPageField();
        footer.AddText(" de ");
        footer.AddNumPagesField();
    }

    private static void AddTitle(Section section, PsychologicalTestReportData data)
    {
        var title = section.AddParagraph("RESULTADOS DE PRUEBA PSICOLÓGICA");
        title.Format.Alignment = ParagraphAlignment.Center;
        title.Format.Font.Bold = true;
        title.Format.Font.Size = 14;
        title.Format.SpaceAfter = Unit.FromPoint(5);

        var call = section.AddParagraph(data.CallName);
        call.Format.Alignment = ParagraphAlignment.Center;
        call.Format.Font.Bold = true;
        call.Format.Font.Size = 10;

        var scope = section.AddParagraph($"Alcance: {data.Scope}");
        scope.Format.Alignment = ParagraphAlignment.Center;
        scope.Format.SpaceAfter = Unit.FromPoint(2);

        var generated = section.AddParagraph(
            $"Fecha de generación: {data.GeneratedAt:dd/MM/yyyy HH:mm}");
        generated.Format.Alignment = ParagraphAlignment.Center;
        generated.Format.SpaceAfter = Unit.FromCentimeter(0.35);
    }

    private static void AddResultsTable(
        Section section,
        IReadOnlyCollection<PsychologicalTestReportRow> rows)
    {
        var table = section.AddTable();
        table.Borders.Width = Unit.FromPoint(0.55);
        table.Borders.Color = Colors.Black;
        table.Rows.LeftIndent = 0;
        table.AddColumn(Unit.FromCentimeter(0.8));
        table.AddColumn(Unit.FromCentimeter(4.0));
        table.AddColumn(Unit.FromCentimeter(2.4));
        table.AddColumn(Unit.FromCentimeter(4.6));
        table.AddColumn(Unit.FromCentimeter(3.5));
        table.AddColumn(Unit.FromCentimeter(3.5));
        table.AddColumn(Unit.FromCentimeter(2.4));
        table.AddColumn(Unit.FromCentimeter(2.6));

        var topSpacer = table.AddRow();
        topSpacer.HeadingFormat = true;
        topSpacer.Height = Unit.FromCentimeter(0.55);
        topSpacer.Borders.Visible = false;

        var header = table.AddRow();
        header.HeadingFormat = true;
        header.VerticalAlignment = VerticalAlignment.Center;
        AddHeaderCell(header.Cells[0], "N.º");
        AddHeaderCell(header.Cells[1], "Inscripción");
        AddHeaderCell(header.Cells[2], "Identificación");
        AddHeaderCell(header.Cells[3], "Aspirante");
        AddHeaderCell(header.Cells[4], "Facultad");
        AddHeaderCell(header.Cells[5], "Programa");
        AddHeaderCell(header.Cells[6], "Perfil");
        AddHeaderCell(header.Cells[7], "Resultado");

        var index = 1;
        foreach (var item in rows)
        {
            var row = table.AddRow();
            row.VerticalAlignment = VerticalAlignment.Center;
            AddCell(row.Cells[0], index.ToString(), ParagraphAlignment.Center);
            AddRegistrationCodeCell(row.Cells[1], item.RegistrationCode);
            AddCell(row.Cells[2], item.Identification);
            AddCell(row.Cells[3], item.ApplicantName);
            AddCell(row.Cells[4], item.Faculty);
            AddCell(row.Cells[5], item.Program);
            AddCell(row.Cells[6], item.ProfileCode);
            AddCell(
                row.Cells[7],
                item.Decision == StageDecisions.Admitted
                    ? "APROBADO"
                    : item.Decision == StageDecisions.NotAdmitted
                        ? "NO APROBADO"
                        : "PENDIENTE",
                ParagraphAlignment.Center);
            index++;
        }
    }

    private static void AddHeaderCell(Cell cell, string value)
    {
        cell.Shading.Color = Color.FromRgb(232, 236, 240);
        var paragraph = cell.AddParagraph(value);
        paragraph.Format.Alignment = ParagraphAlignment.Center;
        paragraph.Format.Font.Bold = true;
        paragraph.Format.Font.Size = 7.5;
        cell.VerticalAlignment = VerticalAlignment.Center;
    }

    private static void AddCell(
        Cell cell,
        string value,
        ParagraphAlignment alignment = ParagraphAlignment.Left)
    {
        var paragraph = cell.AddParagraph(value);
        paragraph.Format.Alignment = alignment;
        paragraph.Format.Font.Size = 7.5;
        paragraph.Format.SpaceBefore = Unit.FromPoint(2);
        paragraph.Format.SpaceAfter = Unit.FromPoint(2);
    }

    private static void AddRegistrationCodeCell(Cell cell, string value)
    {
        var paragraph = cell.AddParagraph(value);
        paragraph.Format.Alignment = ParagraphAlignment.Left;
        paragraph.Format.Font.Size = value.Length switch
        {
            <= 20 => 7.5,
            <= 24 => 6.8,
            _ => 6.1
        };
        paragraph.Format.SpaceBefore = Unit.FromPoint(2);
        paragraph.Format.SpaceAfter = Unit.FromPoint(2);
    }
}
