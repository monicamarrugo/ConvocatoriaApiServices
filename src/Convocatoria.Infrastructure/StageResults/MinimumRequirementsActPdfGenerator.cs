using Convocatoria.Application.StageResults;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Fonts;

namespace Convocatoria.Infrastructure.StageResults;

internal sealed record MinimumRequirementsActRequirement(
    string DocumentName,
    string? Outcome,
    string? Observation);

internal sealed record MinimumRequirementsActData(
    string Faculty,
    string Program,
    string ProfileCode,
    string Identification,
    string ApplicantName,
    string RegistrationCode,
    IReadOnlyCollection<MinimumRequirementsActRequirement> Requirements,
    string Decision,
    string InstitutionalLogoPath);

internal static class MinimumRequirementsActPdfGenerator
{
    private const string Objective =
        "Estandarizar la verificación de requisitos mínimos de los aspirantes en el concurso " +
        "público de méritos para la vinculación de docentes de planta de la Universidad de Cartagena.";

    private const string Scope =
        "Verificación del cumplimiento de requisitos mínimos a partir de los documentos " +
        "aportados por los aspirantes.";

    static MinimumRequirementsActPdfGenerator()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(
                "La generación de actas está configurada para ejecutarse en Windows/IIS.");
        }

        GlobalFontSettings.UseWindowsFontsUnderWindows = true;
    }

    public static byte[] Generate(MinimumRequirementsActData data)
    {
        var document = new Document();
        document.Info.Title = "Formato de verificación de requisitos mínimos";
        document.Info.Subject = "Verificación de requisitos mínimos";

        var normal = document.Styles[StyleNames.Normal]!;
        normal.Font.Name = "Arial";
        normal.Font.Size = 9;
        normal.ParagraphFormat.SpaceAfter = Unit.FromPoint(2);

        var section = document.AddSection();
        section.PageSetup.PageFormat = PageFormat.Letter;
        section.PageSetup.TopMargin = Unit.FromCentimeter(3.25);
        section.PageSetup.BottomMargin = Unit.FromCentimeter(1.45);
        section.PageSetup.LeftMargin = Unit.FromCentimeter(1.65);
        section.PageSetup.RightMargin = Unit.FromCentimeter(1.65);
        section.PageSetup.HeaderDistance = Unit.FromCentimeter(0.45);

        AddInstitutionalHeader(section, data.InstitutionalLogoPath);
        AddTitle(section);
        AddPurpose(section);
        AddApplicantInformation(section, data);
        AddRequirements(section, data.Requirements);
        AddGeneralResult(section, data.Decision);
        AddSignatureSpace(section);

        var renderer = new PdfDocumentRenderer { Document = document };
        renderer.PdfDocument.ViewerPreferences.FitWindow = true;
        renderer.RenderDocument();
        using var output = new MemoryStream();
        renderer.PdfDocument.Save(output, closeStream: false);
        return output.ToArray();
    }

    private static void AddInstitutionalHeader(Section section, string logoPath)
    {
        var header = section.Headers.Primary.AddParagraph();
        header.Format.Alignment = ParagraphAlignment.Center;
        header.Format.SpaceAfter = 0;
        var logo = header.AddImage(logoPath);
        logo.LockAspectRatio = true;
        logo.Width = Unit.FromCentimeter(4.35);
    }

    private static void AddTitle(Section section)
    {
        var title = section.AddParagraph("FORMATO DE VERIFICACIÓN DE REQUISITOS MÍNIMOS");
        title.Format.Alignment = ParagraphAlignment.Center;
        title.Format.Font.Bold = true;
        title.Format.Font.Size = 13;
        title.Format.SpaceAfter = Unit.FromCentimeter(0.22);

        var table = section.AddTable();
        table.Borders.Width = Unit.FromPoint(0.75);
        table.Borders.Color = Colors.Black;
        table.AddColumn(Unit.FromCentimeter(18.25));

        AddCenteredTitleRow(table, "VICERRECTORÍA DE DOCENCIA");
        AddCenteredTitleRow(table, "VERIFICACIÓN DE REQUISITOS MÍNIMOS");

        var spacer = section.AddParagraph();
        spacer.Format.SpaceAfter = Unit.FromCentimeter(0.32);
    }

    private static void AddCenteredTitleRow(Table table, string text)
    {
        var row = table.AddRow();
        row.Height = Unit.FromCentimeter(0.68);
        row.HeightRule = RowHeightRule.AtLeast;
        row.VerticalAlignment = VerticalAlignment.Center;
        var paragraph = row.Cells[0].AddParagraph(text);
        paragraph.Format.Alignment = ParagraphAlignment.Center;
        paragraph.Format.Font.Bold = true;
        paragraph.Format.Font.Size = 11.5;
    }

    private static void AddPurpose(Section section)
    {
        AddLabeledParagraph(section, "Objetivo:", Objective);
        AddLabeledParagraph(section, "Alcance:", Scope);

        var spacer = section.AddParagraph();
        spacer.Format.SpaceAfter = Unit.FromCentimeter(0.28);
    }

    private static void AddLabeledParagraph(Section section, string label, string text)
    {
        var paragraph = section.AddParagraph();
        paragraph.Format.Alignment = ParagraphAlignment.Justify;
        paragraph.Format.Font.Size = 9.5;
        paragraph.AddFormattedText($"{label} ", TextFormat.Bold);
        paragraph.AddText(text);
    }

    private static void AddApplicantInformation(Section section, MinimumRequirementsActData data)
    {
        var table = section.AddTable();
        table.Borders.Width = Unit.FromPoint(0.6);
        table.Borders.Color = Colors.Black;
        table.AddColumn(Unit.FromCentimeter(6.05));
        table.AddColumn(Unit.FromCentimeter(12.2));

        AddInformationRow(table, "FACULTAD", data.Faculty);
        AddInformationRow(table, "PROGRAMA", data.Program);
        AddInformationRow(table, "NOMBRE DEL ASPIRANTE", data.ApplicantName);
        AddInformationRow(table, "IDENTIFICACIÓN", data.Identification);
        AddInformationRow(table, "CÓDIGO DE REGISTRO", data.RegistrationCode);
        AddInformationRow(table, "CÓDIGO DEL PERFIL", data.ProfileCode);

        var spacer = section.AddParagraph();
        spacer.Format.SpaceAfter = Unit.FromCentimeter(0.28);
    }

    private static void AddInformationRow(Table table, string label, string value)
    {
        var row = table.AddRow();
        row.Height = Unit.FromCentimeter(0.52);
        row.HeightRule = RowHeightRule.AtLeast;
        row.VerticalAlignment = VerticalAlignment.Center;
        var labelParagraph = row.Cells[0].AddParagraph(label);
        labelParagraph.Format.Font.Bold = true;
        labelParagraph.Format.Font.Size = 9.2;
        row.Cells[1].AddParagraph(value);
        SetCellPadding(row, 2);
    }

    private static void AddRequirements(
        Section section,
        IReadOnlyCollection<MinimumRequirementsActRequirement> requirements)
    {
        var table = section.AddTable();
        table.Borders.Width = Unit.FromPoint(0.6);
        table.Borders.Color = Colors.Black;
        table.AddColumn(Unit.FromCentimeter(9.1));
        table.AddColumn(Unit.FromCentimeter(1.85));
        table.AddColumn(Unit.FromCentimeter(2.05));
        table.AddColumn(Unit.FromCentimeter(1.85));
        table.AddColumn(Unit.FromCentimeter(3.4));

        var header = table.AddRow();
        header.HeadingFormat = true;
        header.Height = Unit.FromCentimeter(0.78);
        header.HeightRule = RowHeightRule.AtLeast;
        header.VerticalAlignment = VerticalAlignment.Center;
        AddHeaderCell(header.Cells[0], "Requisito mínimo");
        AddHeaderCell(header.Cells[1], "Cumple");
        AddHeaderCell(header.Cells[2], "No cumple");
        AddHeaderCell(header.Cells[3], "No aplica");
        AddHeaderCell(header.Cells[4], "Observación");
        SetCellPadding(header, 1.5);

        var letter = 'a';
        foreach (var requirement in requirements)
        {
            var row = table.AddRow();
            row.Height = Unit.FromCentimeter(1.05);
            row.HeightRule = RowHeightRule.AtLeast;
            row.VerticalAlignment = VerticalAlignment.Center;

            var description = row.Cells[0].AddParagraph($"{letter})  {requirement.DocumentName}");
            description.Format.Alignment = ParagraphAlignment.Justify;
            description.Format.Font.Size = 8.8;

            AddOutcomeMark(row.Cells[1], requirement.Outcome == MinimumRequirementOutcomes.Meets);
            AddOutcomeMark(row.Cells[2], requirement.Outcome == MinimumRequirementOutcomes.DoesNotMeet);
            AddOutcomeMark(row.Cells[3], requirement.Outcome == MinimumRequirementOutcomes.NotApplicable);

            var observation = row.Cells[4].AddParagraph(requirement.Observation ?? string.Empty);
            observation.Format.Font.Size = 8.5;
            SetCellPadding(row, 2);
            letter++;
        }
    }

    private static void AddOutcomeMark(Cell cell, bool selected)
    {
        var paragraph = cell.AddParagraph(selected ? "X" : string.Empty);
        paragraph.Format.Alignment = ParagraphAlignment.Center;
        paragraph.Format.Font.Bold = true;
        paragraph.Format.Font.Size = 11;
    }

    private static void AddGeneralResult(Section section, string decision)
    {
        var paragraph = section.AddParagraph();
        paragraph.Format.SpaceBefore = Unit.FromCentimeter(0.55);
        paragraph.Format.SpaceAfter = Unit.FromCentimeter(0.45);
        paragraph.Format.Font.Size = 10.5;
        paragraph.Format.KeepWithNext = true;
        paragraph.AddFormattedText("ADMITIDO:  ", TextFormat.Bold);
        paragraph.AddText(decision == StageDecisions.Admitted ? "SÍ  X     NO  ___" : "SÍ  ___     NO  X");
    }

    private static void AddSignatureSpace(Section section)
    {
        var heading = section.AddParagraph("FIRMAS COMISIÓN DE REVISIÓN:");
        heading.Format.Font.Bold = true;
        heading.Format.Font.Size = 10.5;
        heading.Format.SpaceAfter = Unit.FromCentimeter(1.05);
        heading.Format.KeepWithNext = true;

        var table = section.AddTable();
        table.AddColumn(Unit.FromCentimeter(5.35));
        table.AddColumn(Unit.FromCentimeter(1.1));
        table.AddColumn(Unit.FromCentimeter(5.35));
        table.AddColumn(Unit.FromCentimeter(1.1));
        table.AddColumn(Unit.FromCentimeter(5.35));

        AddSignatureRow(table, "Miembro de comisión", "Miembro de comisión", "Miembro de comisión");
        AddSignatureRow(table, "Miembro de comisión", "Miembro de comisión", "Delegado central");
    }

    private static void AddSignatureRow(Table table, string first, string second, string third)
    {
        var line = table.AddRow();
        line.Height = Unit.FromCentimeter(0.55);
        line.HeightRule = RowHeightRule.Exactly;
        line.KeepWith = 1;
        AddSignatureLine(line.Cells[0]);
        AddSignatureLine(line.Cells[2]);
        AddSignatureLine(line.Cells[4]);

        var labels = table.AddRow();
        labels.Height = Unit.FromCentimeter(1.2);
        labels.HeightRule = RowHeightRule.AtLeast;
        AddSignatureLabel(labels.Cells[0], first);
        AddSignatureLabel(labels.Cells[2], second);
        AddSignatureLabel(labels.Cells[4], third);
    }

    private static void AddSignatureLine(Cell cell)
    {
        cell.Borders.Bottom.Width = Unit.FromPoint(0.65);
    }

    private static void AddSignatureLabel(Cell cell, string text)
    {
        var paragraph = cell.AddParagraph(text == "Miembro de comisión" ? "Nombre: \n" + text : text);
        paragraph.Format.Alignment = text == "Miembro de comisión"
            ? ParagraphAlignment.Left
            : ParagraphAlignment.Center;
        paragraph.Format.Font.Size = 9;
        paragraph.Format.SpaceBefore = Unit.FromPoint(3);
    }

    private static void AddHeaderCell(Cell cell, string text)
    {
        var paragraph = cell.AddParagraph(text);
        paragraph.Format.Font.Bold = true;
        paragraph.Format.Font.Size = 8.8;
        paragraph.Format.Alignment = ParagraphAlignment.Center;
    }

    private static void SetCellPadding(Row row, double points)
    {
        for (var index = 0; index < row.Cells.Count; index++)
        {
            var cell = row.Cells[index];
            cell.Format.LeftIndent = Unit.FromPoint(points);
            cell.Format.RightIndent = Unit.FromPoint(points);
            cell.Format.SpaceBefore = Unit.FromPoint(points);
            cell.Format.SpaceAfter = Unit.FromPoint(points);
        }
    }
}
