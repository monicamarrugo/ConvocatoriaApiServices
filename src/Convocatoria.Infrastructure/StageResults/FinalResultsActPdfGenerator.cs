using System.Globalization;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Fonts;

namespace Convocatoria.Infrastructure.StageResults;

internal sealed record FinalResultsRow(
    int Number,
    string ProfileCode,
    string RegistrationCode,
    string Identification,
    string Faculty,
    string Program,
    decimal ResumeScore,
    decimal AcademicScore,
    decimal Score,
    bool Eligible);

internal static class FinalResultsActPdfGenerator
{
    private const int RowsPerPage = 14;
    private static readonly CultureInfo ColombianCulture = CultureInfo.GetCultureInfo("es-CO");

    static FinalResultsActPdfGenerator()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(
                "La generación de actas consolidadas está configurada para Windows/IIS.");
        }
        GlobalFontSettings.UseWindowsFontsUnderWindows = true;
    }

    public static byte[] Generate(
        IReadOnlyList<FinalResultsRow> rows,
        string institutionalLogoPath)
    {
        var document = new Document();
        document.Info.Title = "Acta de resultados finales consolidados";
        var normal = document.Styles[StyleNames.Normal]!;
        normal.Font.Name = "Arial";
        normal.Font.Size = 7.5;

        var pages = Paginate(rows);
        for (var pageIndex = 0; pageIndex < pages.Count; pageIndex++)
        {
            var isLastPage = pageIndex == pages.Count - 1;
            var section = document.AddSection();
            ConfigurePage(section);
            if (pageIndex == 0)
            {
                AddHeader(section, institutionalLogoPath, "RESULTADOS FINALES");
                AddStageParameters(section);
            }
            AddResultsTable(section, pages[pageIndex], isLastPage);
            if (isLastPage)
            {
                AddSignatures(section);
            }
        }

        var renderer = new PdfDocumentRenderer { Document = document };
        renderer.PdfDocument.ViewerPreferences.FitWindow = true;
        renderer.RenderDocument();
        using var output = new MemoryStream();
        renderer.PdfDocument.Save(output, closeStream: false);
        return output.ToArray();
    }

    private static IReadOnlyList<IReadOnlyList<FinalResultsRow>> Paginate(
        IReadOnlyList<FinalResultsRow> rows)
    {
        if (rows.Count == 0)
        {
            return [Array.Empty<FinalResultsRow>()];
        }

        return rows.Chunk(RowsPerPage).Select(page => (IReadOnlyList<FinalResultsRow>)page).ToArray();
    }

    private static void ConfigurePage(Section section)
    {
        section.PageSetup.PageWidth = Unit.FromInch(8.5);
        section.PageSetup.PageHeight = Unit.FromInch(13);
        section.PageSetup.Orientation = Orientation.Portrait;
        section.PageSetup.TopMargin = Unit.FromCentimeter(0.85);
        section.PageSetup.BottomMargin = Unit.FromCentimeter(0.75);
        section.PageSetup.LeftMargin = Unit.FromCentimeter(1.05);
        section.PageSetup.RightMargin = Unit.FromCentimeter(1.05);
    }

    private static void AddHeader(Section section, string logoPath, string stageTitle)
    {
        var logoParagraph = section.AddParagraph();
        logoParagraph.Format.Alignment = ParagraphAlignment.Center;
        logoParagraph.Format.SpaceAfter = Unit.FromCentimeter(0.18);
        var logo = logoParagraph.AddImage(logoPath);
        logo.LockAspectRatio = true;
        logo.Width = Unit.FromCentimeter(3.8);

        var title = section.AddParagraph("ACTA DE RESULTADOS FINALES CONSOLIDADOS");
        title.Format.Alignment = ParagraphAlignment.Center;
        title.Format.Font.Name = "Arial";
        title.Format.Font.Size = 13.5;
        title.Format.Font.Bold = true;
        title.Format.SpaceAfter = Unit.FromCentimeter(0.12);

        var subtitle = section.AddTable();
        subtitle.Borders.Width = Unit.FromPoint(0.8);
        subtitle.AddColumn(Unit.FromCentimeter(19.1));
        var row = subtitle.AddRow();
        row.Height = Unit.FromCentimeter(1.2);
        row.HeightRule = RowHeightRule.Exactly;
        row.VerticalAlignment = VerticalAlignment.Center;
        var paragraph = row.Cells[0].AddParagraph();
        paragraph.Format.Alignment = ParagraphAlignment.Center;
        paragraph.Format.Font.Size = 11.2;
        paragraph.Format.Font.Bold = true;
        paragraph.AddText("COMISIÓN CENTRAL DE CONCURSO PÚBLICO DE MÉRITOS\n");
        paragraph.AddText(stageTitle.ToUpperInvariant());

        var spacer = section.AddParagraph();
        spacer.Format.SpaceAfter = Unit.FromCentimeter(0.22);
    }

    private static void AddResultsTable(
        Section section,
        IReadOnlyCollection<FinalResultsRow> rows,
        bool isLastPage)
    {
        var table = section.AddTable();
        table.Borders.Width = Unit.FromPoint(0.55);
        foreach (var width in new[] { 0.6, 1.0, 2.8, 1.9, 2.65, 2.7, 2.65, 2.7, 2.1 })
            table.AddColumn(Unit.FromCentimeter(width));

        var header = table.AddRow();
        header.HeadingFormat = true;
        header.Height = Unit.FromCentimeter(2.35);
        header.HeightRule = RowHeightRule.Exactly;
        header.VerticalAlignment = VerticalAlignment.Center;
        AddHeaderCell(header.Cells[0], "No.");
        AddHeaderCell(header.Cells[1], "IDPERFIL");
        AddHeaderCell(header.Cells[2], "CÓDIGO DE REGISTRO");
        AddHeaderCell(header.Cells[3], "DOCUMENTO DE IDENTIDAD");
        AddHeaderCell(header.Cells[4], "FACULTAD");
        AddHeaderCell(header.Cells[5], "PROGRAMA");
        AddHeaderCell(header.Cells[6], "RESULTADO ESTUDIO Y VALORACIÓN DE HOJA DE VIDA");
        AddHeaderCell(header.Cells[7], "RESULTADO PRUEBA DE COMPETENCIAS ACADÉMICAS");
        AddHeaderCell(header.Cells[8], "PUNTAJE\nOBTENIDO");

        foreach (var item in rows)
        {
            var row = table.AddRow();
            row.Height = Unit.FromCentimeter(1.15);
            row.HeightRule = RowHeightRule.AtLeast;
            row.VerticalAlignment = VerticalAlignment.Center;
            AddValueCell(row.Cells[0], item.Number.ToString(ColombianCulture), true);
            AddValueCell(row.Cells[1], item.ProfileCode, true);
            AddRegistrationCodeCell(row.Cells[2], item.RegistrationCode);
            AddValueCell(row.Cells[3], item.Identification, true);
            AddValueCell(row.Cells[4], item.Faculty, false);
            AddValueCell(row.Cells[5], item.Program, false);
            AddValueCell(row.Cells[6], FormatScore(item.ResumeScore), true);
            AddValueCell(row.Cells[7], FormatScore(item.AcademicScore), true);
            AddValueCell(row.Cells[8], FormatScore(item.Score), true);
        }

        var displayedRows = RowsPerPage;
        for (var index = rows.Count; index < displayedRows; index++)
        {
            var empty = table.AddRow();
            empty.Height = Unit.FromCentimeter(1.15);
            empty.HeightRule = RowHeightRule.Exactly;
            empty.VerticalAlignment = VerticalAlignment.Center;
        }

        var spacer = section.AddParagraph();
        spacer.Format.SpaceAfter = Unit.FromCentimeter(0.35);
    }

    private static void AddSignatures(Section section)
    {
        var heading = section.AddParagraph("FIRMAS COMISIÓN CENTRAL:");
        heading.Format.Font.Bold = true;
        heading.Format.Font.Size = 11;
        heading.Format.SpaceAfter = Unit.FromCentimeter(0.55);
        heading.Format.KeepWithNext = true;

        var table = section.AddTable();
        table.AddColumn(Unit.FromCentimeter(5.75));
        table.AddColumn(Unit.FromCentimeter(0.9));
        table.AddColumn(Unit.FromCentimeter(5.75));
        table.AddColumn(Unit.FromCentimeter(0.9));
        table.AddColumn(Unit.FromCentimeter(5.75));

        AddSignatureGroup(table,
            ("EDNA GOMEZ BUSTAMANTE", "Vicerrectora de Docencia"),
            ("HAROLD GOMEZ ESTRADA", "Vicerrector de Investigación"),
            ("LILIBETH CORREA SOLANO", "Jefe Oficina Asesora Jurídica"));
        AddSignatureGroup(table,
            ("LALIA BLANQUICETT ANAYA", "Jefe Oficina Asesora GH y DP"),
            ("KATIA JOLY VILLAREAL", "Secretaria General"),
            ("CARLOS ANDRES BENAVIDES LEÓN", "Coordinador Académico General"));
    }

    private static void AddStageParameters(Section section)
    {
        var paragraph = section.AddParagraph();
        paragraph.Format.Font.Size = 8.5;
        paragraph.Format.Font.Bold = true;
        paragraph.Format.SpaceAfter = Unit.FromCentimeter(0.2);
        paragraph.AddText("Nota: Se seleccionará al aspirante que haya superado todas las pruebas del concurso y haya obtenido el mayor puntaje global en cada perfil.");
    }

    private static void AddSignatureGroup(
        Table table,
        (string Name, string Role) first,
        (string Name, string Role) second,
        (string Name, string Role) third)
    {
        var line = table.AddRow();
        line.Height = Unit.FromCentimeter(0.55);
        line.HeightRule = RowHeightRule.Exactly;
        line.KeepWith = 2;
        line.Cells[0].Borders.Bottom.Width = Unit.FromPoint(0.65);
        line.Cells[2].Borders.Bottom.Width = Unit.FromPoint(0.65);
        line.Cells[4].Borders.Bottom.Width = Unit.FromPoint(0.65);

        var names = table.AddRow();
        names.Height = Unit.FromCentimeter(0.5);
        names.HeightRule = RowHeightRule.Exactly;
        names.KeepWith = 1;
        AddSignatureText(names.Cells[0], first.Name, true);
        AddSignatureText(names.Cells[2], second.Name, true);
        AddSignatureText(names.Cells[4], third.Name, true);

        var roles = table.AddRow();
        roles.Height = Unit.FromCentimeter(0.62);
        roles.HeightRule = RowHeightRule.Exactly;
        AddSignatureText(roles.Cells[0], first.Role, false);
        AddSignatureText(roles.Cells[2], second.Role, false);
        AddSignatureText(roles.Cells[4], third.Role, false);
    }

    private static void AddHeaderCell(Cell cell, string text)
    {
        var paragraph = cell.AddParagraph(text);
        paragraph.Format.Alignment = ParagraphAlignment.Center;
        paragraph.Format.Font.Bold = true;
        paragraph.Format.Font.Size = 6.4;
    }

    private static void AddValueCell(Cell cell, string text, bool centered)
    {
        var paragraph = cell.AddParagraph(text);
        paragraph.Format.Alignment = centered ? ParagraphAlignment.Center : ParagraphAlignment.Left;
        paragraph.Format.Font.Size = 6.5;
        paragraph.Format.LeftIndent = Unit.FromPoint(1.2);
        paragraph.Format.RightIndent = Unit.FromPoint(1.2);
    }

    private static void AddRegistrationCodeCell(Cell cell, string registrationCode)
    {
        var value = registrationCode.Trim();
        const int charactersPerLine = 14;
        var lines = Enumerable.Range(0, (value.Length + charactersPerLine - 1) / charactersPerLine)
            .Select(index => value.Substring(
                index * charactersPerLine,
                Math.Min(charactersPerLine, value.Length - index * charactersPerLine)));
        var paragraph = cell.AddParagraph(string.Join("\n", lines));
        paragraph.Format.Alignment = ParagraphAlignment.Center;
        paragraph.Format.Font.Size = 6.2;
        paragraph.Format.LeftIndent = 0;
        paragraph.Format.RightIndent = 0;
    }

    private static void AddSignatureText(Cell cell, string text, bool bold)
    {
        var paragraph = cell.AddParagraph(text);
        paragraph.Format.Alignment = ParagraphAlignment.Left;
        paragraph.Format.Font.Size = 8;
        paragraph.Format.Font.Bold = bold;
        paragraph.Format.SpaceBefore = Unit.FromPoint(1.5);
    }

    private static string FormatScore(decimal value) =>
        value.ToString("0.####", ColombianCulture);
}
