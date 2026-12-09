using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Fonts;

namespace Convocatoria.Infrastructure.StageResults;

internal static class DefinitiveResultsActPdfGenerator
{
    private const int RowsPerPage = 10;

    static DefinitiveResultsActPdfGenerator()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(
                "La generación de actas consolidadas está configurada para Windows/IIS.");
        }
        GlobalFontSettings.UseWindowsFontsUnderWindows = true;
    }

    public static byte[] Generate(
        IReadOnlyList<MinimumRequirementsConsolidatedRow> rows,
        string institutionalLogoPath, string stageCode)
    {
        var document = new Document();
        document.Info.Title = "Acta de resultados definitivos después de reclamaciones - " + stageCode;
        var normal = document.Styles[StyleNames.Normal]!;
        normal.Font.Name = "Arial";
        normal.Font.Size = 8;

        var pages = Math.Max(1, (int)Math.Ceiling(rows.Count / (double)RowsPerPage));
        for (var pageIndex = 0; pageIndex < pages; pageIndex++)
        {
            var section = document.AddSection();
            section.PageSetup.PageFormat = PageFormat.Letter;
            section.PageSetup.Orientation = Orientation.Portrait;
            section.PageSetup.TopMargin = Unit.FromCentimeter(1.05);
            section.PageSetup.BottomMargin = Unit.FromCentimeter(0.9);
            section.PageSetup.LeftMargin = Unit.FromCentimeter(1.05);
            section.PageSetup.RightMargin = Unit.FromCentimeter(1.05);

            AddHeader(section, institutionalLogoPath, stageCode);
            AddResultsTable(section, rows.Skip(pageIndex * RowsPerPage).Take(RowsPerPage).ToArray());
            if (pageIndex == pages - 1)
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

    private static void AddHeader(Section section, string logoPath, string stageCode)
    {
        var logoParagraph = section.AddParagraph();
        logoParagraph.Format.Alignment = ParagraphAlignment.Center;
        logoParagraph.Format.SpaceAfter = Unit.FromCentimeter(0.25);
        var logo = logoParagraph.AddImage(logoPath);
        logo.LockAspectRatio = true;
        logo.Width = Unit.FromCentimeter(4.25);

        var subtitle = section.AddTable();
        subtitle.Borders.Width = Unit.FromPoint(0.8);
        subtitle.AddColumn(Unit.FromCentimeter(19.35));
        var row = subtitle.AddRow();
        row.Height = Unit.FromCentimeter(1.8);
        row.HeightRule = RowHeightRule.Exactly;
        row.VerticalAlignment = VerticalAlignment.Center;
        var paragraph = row.Cells[0].AddParagraph();
        paragraph.Format.Alignment = ParagraphAlignment.Center;
        paragraph.Format.Font.Size = 10;
        paragraph.Format.Font.Bold = true;
        paragraph.AddText("COMISIÓN CENTRAL DE CONCURSO PÚBLICO DE MÉRITOS\n");
        paragraph.AddText(stageCode switch {
            "REQUISITOS_MINIMOS" => "LISTADO DEFINITIVO DE VERIFICACIÓN DE REQUISITOS MÍNIMOS",
            "HOJA_VIDA" => "LISTADO DEFINITIVO DE ESTUDIO Y VALORACIÓN DE HOJA DE VIDA",
            _ => "LISTADO DEFINITIVO DE PRUEBA DE COMPETENCIAS ACADÉMICAS"
        });


        var spacer = section.AddParagraph();
        spacer.Format.SpaceAfter = Unit.FromCentimeter(0.28);
    }

    private static void AddResultsTable(
        Section section,
        IReadOnlyCollection<MinimumRequirementsConsolidatedRow> rows)
    {
        var table = section.AddTable();
        table.Borders.Width = Unit.FromPoint(0.6);
        table.AddColumn(Unit.FromCentimeter(0.8));
        table.AddColumn(Unit.FromCentimeter(1.4));
        table.AddColumn(Unit.FromCentimeter(4.1));
        table.AddColumn(Unit.FromCentimeter(2.8));
        table.AddColumn(Unit.FromCentimeter(3.2));
        table.AddColumn(Unit.FromCentimeter(3.4));
        table.AddColumn(Unit.FromCentimeter(3.65));

        var header = table.AddRow();
        header.HeadingFormat = true;
        header.Height = Unit.FromCentimeter(1.05);
        header.HeightRule = RowHeightRule.Exactly;
        header.VerticalAlignment = VerticalAlignment.Center;
        AddHeaderCell(header.Cells[0], "No.");
        AddHeaderCell(header.Cells[1], "IDPERFIL");
        AddHeaderCell(header.Cells[2], "CÓDIGO DE REGISTRO");
        AddHeaderCell(header.Cells[3], "DOCUMENTO DE IDENTIDAD");
        AddHeaderCell(header.Cells[4], "FACULTAD");
        AddHeaderCell(header.Cells[5], "PROGRAMA");
        AddHeaderCell(header.Cells[6], "RESULTADO");

        foreach (var item in rows)
        {
            var row = table.AddRow();
            row.Height = Unit.FromCentimeter(1.05);
            row.HeightRule = RowHeightRule.Exactly;
            row.VerticalAlignment = VerticalAlignment.Center;
            AddValueCell(row.Cells[0], item.Number.ToString(), true);
            AddValueCell(row.Cells[1], item.ProfileCode, true);
            AddRegistrationCodeCell(row.Cells[2], item.RegistrationCode);
            AddValueCell(row.Cells[3], item.Identification, true);
            AddValueCell(row.Cells[4], item.Faculty, false);
            AddValueCell(row.Cells[5], item.Program, false);
            AddValueCell(row.Cells[6], item.Result, true);
        }

        for (var index = rows.Count; index < RowsPerPage; index++)
        {
            var empty = table.AddRow();
            empty.Height = Unit.FromCentimeter(1.05);
            empty.HeightRule = RowHeightRule.Exactly;
            empty.VerticalAlignment = VerticalAlignment.Center;
        }

        var spacer = section.AddParagraph();
        spacer.Format.SpaceAfter = Unit.FromCentimeter(0.45);
    }

    private static void AddSignatures(Section section)
    {
        var heading = section.AddParagraph("FIRMAS COMISIÓN CENTRAL:");
        heading.Format.Font.Bold = true;
        heading.Format.Font.Size = 11.5;
        heading.Format.SpaceAfter = Unit.FromCentimeter(0.75);
        heading.Format.KeepWithNext = true;

        var table = section.AddTable();
        table.AddColumn(Unit.FromCentimeter(5.85));
        table.AddColumn(Unit.FromCentimeter(0.9));
        table.AddColumn(Unit.FromCentimeter(5.85));
        table.AddColumn(Unit.FromCentimeter(0.9));
        table.AddColumn(Unit.FromCentimeter(5.85));

        AddSignatureGroup(table,
            ("EDNA GOMEZ BUSTAMANTE", "Vicerrectora de Docencia"),
            ("HAROLD GOMEZ ESTRADA", "Vicerrector de Investigación"),
            ("LILIBETH CORREA SOLANO", "Jefe Oficina Asesora Jurídica"));
        AddSignatureGroup(table,
            ("LALIA BLANQUICETT ANAYA", "Jefe Oficina Asesora GH y DP"),
            ("KATIA JOLY VILLAREAL", "Secretaria General"),
            ("CARLOS ANDRES BENAVIDES LEÓN", "Coordinador Académico General"));
    }

    private static void AddSignatureGroup(
        Table table,
        (string Name, string Role) first,
        (string Name, string Role) second,
        (string Name, string Role) third)
    {
        var line = table.AddRow();
        line.Height = Unit.FromCentimeter(0.65);
        line.HeightRule = RowHeightRule.Exactly;
        line.KeepWith = 2;
        line.Cells[0].Borders.Bottom.Width = Unit.FromPoint(0.65);
        line.Cells[2].Borders.Bottom.Width = Unit.FromPoint(0.65);
        line.Cells[4].Borders.Bottom.Width = Unit.FromPoint(0.65);

        var names = table.AddRow();
        names.Height = Unit.FromCentimeter(0.55);
        names.HeightRule = RowHeightRule.Exactly;
        names.KeepWith = 1;
        AddSignatureText(names.Cells[0], first.Name, true);
        AddSignatureText(names.Cells[2], second.Name, true);
        AddSignatureText(names.Cells[4], third.Name, true);

        var roles = table.AddRow();
        roles.Height = Unit.FromCentimeter(0.75);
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
        paragraph.Format.Font.Size = 8.5;
    }

    private static void AddValueCell(Cell cell, string text, bool centered)
    {
        var paragraph = cell.AddParagraph(text);
        paragraph.Format.Alignment = centered ? ParagraphAlignment.Center : ParagraphAlignment.Left;
        paragraph.Format.Font.Size = 7.2;
        paragraph.Format.LeftIndent = Unit.FromPoint(1.5);
        paragraph.Format.RightIndent = Unit.FromPoint(1.5);
    }

    private static void AddRegistrationCodeCell(Cell cell, string registrationCode)
    {
        var code = registrationCode?.Trim() ?? string.Empty;
        var paragraph = cell.AddParagraph();
        paragraph.Format.Alignment = ParagraphAlignment.Center;
        paragraph.Format.Font.Size = code.Length > 24 ? 6 : code.Length > 20 ? 6.6 : 7.2;
        paragraph.Format.LeftIndent = Unit.FromPoint(1.5);
        paragraph.Format.RightIndent = Unit.FromPoint(1.5);

        if (code.Length > 24)
        {
            var midpoint = (int)Math.Ceiling(code.Length / 2d);
            paragraph.AddText(code[..midpoint]);
            paragraph.AddLineBreak();
            paragraph.AddText(code[midpoint..]);
            return;
        }

        paragraph.AddText(code);
    }

    private static void AddSignatureText(Cell cell, string text, bool bold)
    {
        var paragraph = cell.AddParagraph(text);
        paragraph.Format.Alignment = ParagraphAlignment.Left;
        paragraph.Format.Font.Size = 8.5;
        paragraph.Format.Font.Bold = bold;
        paragraph.Format.SpaceBefore = Unit.FromPoint(2);
    }
}
