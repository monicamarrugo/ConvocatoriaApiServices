using System.Globalization;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Fonts;

namespace Convocatoria.Infrastructure.StageResults;

internal sealed record WeightedConsolidatedRow(
    int Number,
    string ProfileCode,
    string RegistrationCode,
    string Identification,
    string Faculty,
    string Program,
    decimal Score,
    string Result);

internal static class WeightedConsolidatedActPdfGenerator
{
    private const int RowsPerPage = 10;
    private static readonly CultureInfo ColombianCulture = CultureInfo.GetCultureInfo("es-CO");

    static WeightedConsolidatedActPdfGenerator()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(
                "La generación de actas consolidadas está configurada para Windows/IIS.");
        }
        GlobalFontSettings.UseWindowsFontsUnderWindows = true;
    }

    public static byte[] Generate(
        IReadOnlyList<WeightedConsolidatedRow> rows,
        string stageTitle,
        decimal weightingFactor,
        string institutionalLogoPath)
    {
        if (weightingFactor is <= 0 or > 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(weightingFactor),
                "El factor de ponderación debe ser mayor que cero y menor o igual que uno.");
        }

        var document = new Document();
        document.Info.Title = $"Acta de resultados finales consolidados - {stageTitle}";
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
                AddHeader(section, institutionalLogoPath, stageTitle);
                AddStageParameters(section, weightingFactor);
            }
            AddResultsTable(section, pages[pageIndex], weightingFactor, isLastPage);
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

    private static IReadOnlyList<IReadOnlyList<WeightedConsolidatedRow>> Paginate(
        IReadOnlyList<WeightedConsolidatedRow> rows)
    {
        if (rows.Count == 0)
        {
            return [Array.Empty<WeightedConsolidatedRow>()];
        }

        var pages = new List<IReadOnlyList<WeightedConsolidatedRow>>();
        var offset = 0;
        var remaining = rows.Count;
        const int signaturePageCapacity = 7;
        while (remaining > signaturePageCapacity)
        {
            var pageCapacity = pages.Count == 0 ? RowsPerPage - 1 : RowsPerPage;
            var take = remaining > pageCapacity
                ? pageCapacity
                : remaining - signaturePageCapacity;
            pages.Add(rows.Skip(offset).Take(take).ToArray());
            offset += take;
            remaining -= take;
        }
        pages.Add(rows.Skip(offset).Take(remaining).ToArray());
        return pages;
    }

    private static void ConfigurePage(Section section)
    {
        section.PageSetup.PageFormat = PageFormat.Letter;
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

        var subtitle = section.AddTable();
        subtitle.Borders.Width = Unit.FromPoint(0.8);
        subtitle.AddColumn(Unit.FromCentimeter(19.1));
        var row = subtitle.AddRow();
        row.Height = Unit.FromCentimeter(1.65);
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
        IReadOnlyCollection<WeightedConsolidatedRow> rows,
        decimal weightingFactor,
        bool isLastPage)
    {
        var table = section.AddTable();
        table.Borders.Width = Unit.FromPoint(0.55);
        table.AddColumn(Unit.FromCentimeter(0.7));
        table.AddColumn(Unit.FromCentimeter(1.1));
        table.AddColumn(Unit.FromCentimeter(3.4));
        table.AddColumn(Unit.FromCentimeter(3.0));
        table.AddColumn(Unit.FromCentimeter(2.0));
        table.AddColumn(Unit.FromCentimeter(2.15));
        table.AddColumn(Unit.FromCentimeter(1.4));
        table.AddColumn(Unit.FromCentimeter(2.2));
        table.AddColumn(Unit.FromCentimeter(3.0));

        var header = table.AddRow();
        header.HeadingFormat = true;
        header.Height = Unit.FromCentimeter(1.3);
        header.HeightRule = RowHeightRule.Exactly;
        header.VerticalAlignment = VerticalAlignment.Center;
        AddHeaderCell(header.Cells[0], "No.");
        AddHeaderCell(header.Cells[1], "PERFIL");
        AddHeaderCell(header.Cells[2], "CÓDIGO DE REGISTRO");
        AddHeaderCell(header.Cells[3], "DOCUMENTO DE IDENTIDAD");
        AddHeaderCell(header.Cells[4], "FACULTAD");
        AddHeaderCell(header.Cells[5], "PROGRAMA");
        AddHeaderCell(header.Cells[6], "PUNTAJE");
        AddHeaderCell(header.Cells[7], "RESULTADO DE LA ETAPA");
        AddHeaderCell(header.Cells[8], "PORCENTAJE PONDERADO");

        foreach (var item in rows)
        {
            var row = table.AddRow();
            row.Height = Unit.FromCentimeter(1.15);
            row.HeightRule = RowHeightRule.Exactly;
            row.VerticalAlignment = VerticalAlignment.Center;
            AddValueCell(row.Cells[0], item.Number.ToString(ColombianCulture), true);
            AddValueCell(row.Cells[1], item.ProfileCode, true);
            AddRegistrationCodeCell(row.Cells[2], item.RegistrationCode);
            AddValueCell(row.Cells[3], item.Identification, true);
            AddValueCell(row.Cells[4], item.Faculty, false);
            AddValueCell(row.Cells[5], item.Program, false);
            AddValueCell(row.Cells[6], FormatScore(item.Score), true);
            AddValueCell(row.Cells[7], item.Result, true);
            AddValueCell(
                row.Cells[8],
                FormatScore(Math.Round(item.Score * weightingFactor, 2, MidpointRounding.AwayFromZero)),
                true);
        }

        var displayedRows = isLastPage ? Math.Max(rows.Count, 7) : RowsPerPage;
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

    private static void AddStageParameters(Section section, decimal weightingFactor)
    {
        var paragraph = section.AddParagraph();
        paragraph.Format.Font.Size = 8.5;
        paragraph.Format.Font.Bold = true;
        paragraph.Format.SpaceAfter = Unit.FromCentimeter(0.2);
        paragraph.AddText("PUNTAJE MÍNIMO EXIGIBLE: 70/100");
        paragraph.AddLineBreak();
        paragraph.AddText(
            $"VALOR PORCENTUAL: {(weightingFactor * 100).ToString("0", ColombianCulture)}%");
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
        value.ToString("0.##", ColombianCulture);
}
