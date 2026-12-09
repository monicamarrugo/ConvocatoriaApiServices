using Convocatoria.Application.StageResults;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Fonts;

namespace Convocatoria.Infrastructure.StageResults;

internal static class ResumeEvaluationPdfGenerator
{
    static ResumeEvaluationPdfGenerator()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(
                "La generación del formato de hoja de vida está configurada para Windows/IIS.");
        }

        GlobalFontSettings.UseWindowsFontsUnderWindows = true;
    }

    public static byte[] Generate(
        ResumeEvaluationDto evaluation,
        string institutionalLogoPath,
        bool includeSignatures = true)
    {
        var document = new Document();
        document.Info.Title = "Estudio y valoración de hoja de vida";
        document.Info.Subject = evaluation.ApplicantName;

        var normal = document.Styles[StyleNames.Normal]!;
        normal.Font.Name = "Arial";
        normal.Font.Size = 8;

        var section = document.AddSection();
        section.PageSetup.PageFormat = PageFormat.Letter;
        section.PageSetup.Orientation = Orientation.Portrait;
        section.PageSetup.TopMargin = Unit.FromCentimeter(2.8);
        section.PageSetup.BottomMargin = Unit.FromCentimeter(1.4);
        section.PageSetup.LeftMargin = Unit.FromCentimeter(1.2);
        section.PageSetup.RightMargin = Unit.FromCentimeter(1.2);
        section.PageSetup.HeaderDistance = Unit.FromCentimeter(0.3);
        section.PageSetup.FooterDistance = Unit.FromCentimeter(0.5);

        AddHeader(section, institutionalLogoPath);
        AddFooter(section);
        AddTitle(section);
        AddPurpose(section);
        AddApplicantData(section, evaluation);
        AddMinimumScore(section, evaluation.Rubric.MinimumScore);
        AddEvaluationTable(section, evaluation);
        AddClosing(section, evaluation, includeSignatures);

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
        logo.Width = Unit.FromCentimeter(3.6);
    }

    private static void AddFooter(Section section)
    {
        var footer = section.Footers.Primary.AddParagraph();
        footer.Format.Alignment = ParagraphAlignment.Center;
        footer.Format.Font.Size = 7;
        footer.AddText("Página ");
        footer.AddPageField();
        footer.AddText(" de ");
        footer.AddNumPagesField();
    }

    private static void AddTitle(Section section)
    {
        var title = section.AddParagraph("FORMATO ESTUDIO Y VALORACIÓN DE HOJA DE VIDA");
        title.Format.Alignment = ParagraphAlignment.Center;
        title.Format.Font.Bold = true;
        title.Format.Font.Size = 13;
        title.Format.SpaceAfter = Unit.FromCentimeter(0.35);

        var box = section.AddTable();
        box.Borders.Width = Unit.FromPoint(0.7);
        box.AddColumn(Unit.FromCentimeter(17.3));
        var row = box.AddRow();
        var paragraph = row.Cells[0].AddParagraph(
            "VICERRECTORÍA DE DOCENCIA\nESTUDIO Y VALORACIÓN DE HOJA DE VIDA");
        paragraph.Format.Alignment = ParagraphAlignment.Center;
        paragraph.Format.Font.Bold = true;
        paragraph.Format.Font.Size = 10;
        paragraph.Format.SpaceBefore = Unit.FromPoint(4);
        paragraph.Format.SpaceAfter = Unit.FromPoint(4);
    }

    private static void AddPurpose(Section section)
    {
        var purpose = section.AddParagraph();
        purpose.Format.SpaceBefore = Unit.FromPoint(5);
        purpose.Format.SpaceAfter = Unit.FromPoint(5);
        purpose.AddFormattedText("Objetivo: ", TextFormat.Bold);
        purpose.AddText(
            "Evaluar la hoja de vida de los aspirantes del concurso público de méritos para la "
            + "vinculación de docentes de planta de la Universidad de Cartagena, en el marco del Plan "
            + "de Formalización Laboral regulado por el Decreto No.391 de 2025.\n");
        purpose.AddFormattedText("Alcance: ", TextFormat.Bold);
        purpose.AddText(
            "Corroboración de los soportes de la hoja de vida aportados por los aspirantes.");
    }

    private static void AddApplicantData(
        Section section,
        ResumeEvaluationDto evaluation)
    {
        var table = section.AddTable();
        table.Borders.Width = Unit.FromPoint(0.55);
        table.AddColumn(Unit.FromCentimeter(5.2));
        table.AddColumn(Unit.FromCentimeter(12.1));

        AddDataRow(table, "FACULTAD", evaluation.Faculty);
        AddDataRow(table, "PROGRAMA", evaluation.Program);
        AddDataRow(table, "NOMBRE DEL ASPIRANTE", evaluation.ApplicantName);
        AddDataRow(table, "IDENTIFICACIÓN", evaluation.Identification);
        AddDataRow(table, "CÓDIGO DEL PERFIL", evaluation.ProfileCode);
        AddDataRow(table, "CÓDIGO DE REGISTRO", evaluation.RegistrationCode);
    }

    private static void AddDataRow(Table table, string label, string value)
    {
        var row = table.AddRow();
        row.VerticalAlignment = VerticalAlignment.Center;
        var labelParagraph = row.Cells[0].AddParagraph(label);
        labelParagraph.Format.Font.Bold = true;
        labelParagraph.Format.SpaceBefore = Unit.FromPoint(2);
        labelParagraph.Format.SpaceAfter = Unit.FromPoint(2);
        var valueParagraph = row.Cells[1].AddParagraph(value);
        valueParagraph.Format.SpaceBefore = Unit.FromPoint(2);
        valueParagraph.Format.SpaceAfter = Unit.FromPoint(2);
    }

    private static void AddMinimumScore(Section section, decimal minimumScore)
    {
        var paragraph = section.AddParagraph(
            $"PUNTAJE MÍNIMO EXIGIBLE: {FormatScore(minimumScore)}/100");
        paragraph.Format.Font.Bold = true;
        paragraph.Format.Font.Size = 10;
        paragraph.Format.SpaceBefore = Unit.FromCentimeter(0.35);
        paragraph.Format.SpaceAfter = Unit.FromPoint(0);

        var percentage = section.AddParagraph("VALOR PORCENTUAL: 60%");
        percentage.Format.Font.Bold = true;
        percentage.Format.Font.Size = 10;
        percentage.Format.SpaceAfter = Unit.FromCentimeter(0.25);
    }

    private static void AddEvaluationTable(
        Section section,
        ResumeEvaluationDto evaluation)
    {
        var selections = evaluation.Selections.ToDictionary(
            item => SelectionKey(item.CategoryCode, item.CriterionCode, item.ProductNumber),
            StringComparer.OrdinalIgnoreCase);
        var categoryTotals = evaluation.CategoryTotals.ToDictionary(
            item => item.CategoryCode,
            item => item.Score,
            StringComparer.OrdinalIgnoreCase);
        var aspectTotals = evaluation.AspectTotals.ToDictionary(
            item => item.AspectCode,
            item => item.Score,
            StringComparer.OrdinalIgnoreCase);

        var table = section.AddTable();
        table.Borders.Width = Unit.FromPoint(0.45);
        table.Borders.Color = Colors.Black;
        table.Rows.LeftIndent = 0;
        table.AddColumn(Unit.FromCentimeter(6.0));
        table.AddColumn(Unit.FromCentimeter(4.2));
        table.AddColumn(Unit.FromCentimeter(1.8));
        table.AddColumn(Unit.FromCentimeter(1.8));
        table.AddColumn(Unit.FromCentimeter(1.8));
        table.AddColumn(Unit.FromCentimeter(1.8));

        var header = table.AddRow();
        header.HeadingFormat = true;
        header.VerticalAlignment = VerticalAlignment.Center;
        AddHeaderCell(header.Cells[0], "ASPECTO EVALUADO");
        AddHeaderCell(header.Cells[1], "NOMBRE DEL PRODUCTO");
        AddHeaderCell(header.Cells[2], "PPP*");
        AddHeaderCell(header.Cells[3], "PPCP**");
        AddHeaderCell(header.Cells[4], "PMT***");
        AddHeaderCell(header.Cells[5], "PA****");

        foreach (var aspect in evaluation.Rubric.Aspects.OrderBy(item => item.Order))
        {
            var aspectRow = table.AddRow();
            aspectRow.Shading.Color = Color.FromRgb(238, 238, 238);
            AddCell(aspectRow.Cells[0], aspect.Name.ToUpperInvariant(), bold: true);
            AddCell(aspectRow.Cells[4], FormatScore(aspect.MaximumScore), true, ParagraphAlignment.Center);
            AddCell(
                aspectRow.Cells[5],
                FormatScore(aspectTotals.GetValueOrDefault(aspect.Code)),
                true,
                ParagraphAlignment.Center);

            foreach (var category in aspect.Categories.OrderBy(item => item.Order))
            {
                var categoryRow = table.AddRow();
                categoryRow.Shading.Color = Color.FromRgb(249, 249, 249);
                AddCell(categoryRow.Cells[0], category.Name, bold: true);
                AddCell(
                    categoryRow.Cells[3],
                    FormatScore(category.CategoryMaximum),
                    true,
                    ParagraphAlignment.Center);
                AddCell(
                    categoryRow.Cells[5],
                    FormatScore(categoryTotals.GetValueOrDefault(category.Code)),
                    true,
                    ParagraphAlignment.Center);

                if (category.SelectionMode == ResumeSelectionModes.Repeatable)
                {
                    for (var product = 1; product <= category.MaximumProducts; product++)
                    {
                        AddProductCriteriaRows(table, category, product, selections);
                    }
                }
                else
                {
                    foreach (var criterion in category.Criteria.OrderBy(item => item.Order))
                    {
                        if (category.Code == "DOCENCIA_NIVEL_INGLES"
                            && criterion.Code == "DIPLOMADO_DOCENCIA")
                        {
                            var teachingHeader = table.AddRow();
                            AddCell(
                                teachingHeader.Cells[0],
                                "3. Formación en docencia universitaria",
                                bold: true);
                        }

                        var productNumber = category.SelectionMode == ResumeSelectionModes.Independent
                            ? criterion.Order
                            : 1;
                        var key = SelectionKey(category.Code, criterion.Code, productNumber);
                        selections.TryGetValue(key, out var selected);
                        var row = table.AddRow();
                        AddCell(row.Cells[0], criterion.Name);
                        AddCell(row.Cells[1], SelectionDisplay(selected));
                        AddCell(row.Cells[2], FormatScore(criterion.ProductScore), alignment: ParagraphAlignment.Center);
                        AddCell(
                            row.Cells[5],
                            FormatScore(selected?.AssignedScore ?? 0),
                            alignment: ParagraphAlignment.Center);
                    }
                }
            }
        }

        var totalRow = table.AddRow();
        totalRow.Shading.Color = Color.FromRgb(255, 247, 204);
        AddCell(totalRow.Cells[0], "PUNTAJE TOTAL", bold: true);
        totalRow.Cells[0].MergeRight = 4;
        AddCell(
            totalRow.Cells[5],
            FormatScore(evaluation.TotalScore),
            true,
            ParagraphAlignment.Center);
    }

    private static void AddProductCriteriaRows(
        Table table,
        ResumeCategoryDto category,
        int productNumber,
        IReadOnlyDictionary<string, ResumeSelectionDto> selections)
    {
        var selected = category.Criteria
            .Select(criterion =>
            {
                selections.TryGetValue(
                    SelectionKey(category.Code, criterion.Code, productNumber),
                    out var value);
                return value;
            })
            .FirstOrDefault(value => value is not null);
        var selectedCriterion = selected is null
            ? null
            : category.Criteria.FirstOrDefault(criterion =>
                string.Equals(criterion.Code, selected.CriterionCode, StringComparison.OrdinalIgnoreCase));
        var first = true;
        foreach (var criterion in category.Criteria.OrderBy(item => item.Order))
        {
            selections.TryGetValue(
                SelectionKey(category.Code, criterion.Code, productNumber),
                out var criterionSelection);
            var row = table.AddRow();
            AddCell(
                row.Cells[0],
                first
                    ? $"{ProductLabel(category.Code)} {productNumber}\n{criterion.Name}"
                    : criterion.Name);
            AddCell(
                row.Cells[1],
                first && selectedCriterion is not null
                    ? SelectionDisplay(selected)
                    : string.Empty);
            AddCell(row.Cells[2], FormatScore(criterion.ProductScore), alignment: ParagraphAlignment.Center);
            AddCell(
                row.Cells[5],
                FormatScore(criterionSelection?.AssignedScore ?? 0),
                alignment: ParagraphAlignment.Center);
            first = false;
        }
    }

    private static string SelectionDisplay(ResumeSelectionDto? selection)
    {
        if (selection is null)
        {
            return string.Empty;
        }

        // El formato institucional solo admite el nombre principal del producto.
        // Los campos configurables se conservan en la evaluación y en pantalla,
        // pero no forman parte del acta descargable.
        return selection.ProductName?.Trim() ?? string.Empty;
    }

    private static void AddClosing(
        Section section,
        ResumeEvaluationDto evaluation,
        bool includeSignatures)
    {
        var notes = section.AddParagraph(
            "*PPP: Puntaje por producto  **PPCP: Puntaje por categoría de producto  "
            + "***PMT: Puntaje máximo  ****PA: Puntaje asignado");
        notes.Format.SpaceBefore = Unit.FromCentimeter(0.35);
        notes.Format.SpaceAfter = Unit.FromCentimeter(0.35);

        var eligible = section.AddParagraph(
            $"APROBADO:  SÍ {(evaluation.Decision == StageDecisions.Admitted ? "X" : "___")}   "
            + $"NO {(evaluation.Decision == StageDecisions.NotAdmitted ? "X" : "___")}");
        eligible.Format.Font.Bold = true;
        eligible.Format.Font.Size = 10;
        eligible.Format.SpaceAfter = Unit.FromCentimeter(0.3);

        var observations = section.AddParagraph();
        observations.AddFormattedText("OBSERVACIONES: ", TextFormat.Bold);
        observations.AddText(
            string.IsNullOrWhiteSpace(evaluation.GeneralObservation)
                ? "________________________________________________________________"
                : evaluation.GeneralObservation);
        observations.Format.SpaceAfter = Unit.FromCentimeter(0.55);

        if (!includeSignatures) return;

        var signaturesTitle = section.AddParagraph("FIRMAS COMISIÓN DE REVISIÓN:");
        signaturesTitle.Format.Font.Bold = true;
        signaturesTitle.Format.Font.Size = 10;
        signaturesTitle.Format.SpaceAfter = Unit.FromCentimeter(0.8);

        var signatures = section.AddTable();
        signatures.AddColumn(Unit.FromCentimeter(5.5));
        signatures.AddColumn(Unit.FromCentimeter(5.5));
        signatures.AddColumn(Unit.FromCentimeter(5.5));
        AddSignatureRow(signatures, "Miembro de comisión", "Miembro de comisión", "Miembro de comisión");
        AddSignatureRow(signatures, "Miembro de comisión", "Miembro de comisión", "Delegado central");
    }

    private static void AddSignatureRow(
        Table table,
        string firstLabel,
        string secondLabel,
        string thirdLabel)
    {
        var row = table.AddRow();
        row.Height = Unit.FromCentimeter(1.5);
        row.VerticalAlignment = VerticalAlignment.Bottom;
        AddSignature(row.Cells[0], firstLabel);
        AddSignature(row.Cells[1], secondLabel);
        AddSignature(row.Cells[2], thirdLabel);
    }

    private static void AddSignature(Cell cell, string label)
    {
        var paragraph = cell.AddParagraph($"____________________\nNombre:\n{label}");
        paragraph.Format.Alignment = ParagraphAlignment.Center;
        paragraph.Format.Font.Size = 8;
    }

    private static void AddHeaderCell(Cell cell, string value)
    {
        cell.Shading.Color = Color.FromRgb(232, 236, 240);
        var paragraph = cell.AddParagraph(value);
        paragraph.Format.Alignment = ParagraphAlignment.Center;
        paragraph.Format.Font.Bold = true;
        paragraph.Format.Font.Size = 7;
        paragraph.Format.SpaceBefore = Unit.FromPoint(3);
        paragraph.Format.SpaceAfter = Unit.FromPoint(3);
    }

    private static void AddCell(
        Cell cell,
        string value,
        bool bold = false,
        ParagraphAlignment alignment = ParagraphAlignment.Left)
    {
        var paragraph = cell.AddParagraph(value);
        paragraph.Format.Alignment = alignment;
        paragraph.Format.Font.Bold = bold;
        paragraph.Format.Font.Size = 7;
        paragraph.Format.SpaceBefore = Unit.FromPoint(1.5);
        paragraph.Format.SpaceAfter = Unit.FromPoint(1.5);
    }

    private static string SelectionKey(
        string categoryCode,
        string criterionCode,
        int productNumber) =>
        $"{categoryCode}|{criterionCode}|{productNumber}";

    private static string ProductLabel(string categoryCode) =>
        categoryCode switch
        {
            "LIBROS" => "Libro",
            "CAPITULOS_LIBRO" => "Capítulo de libro",
            "ARTICULOS" => "Artículo",
            "VIDEOS" => "Video",
            "SOFTWARE" => "Software",
            _ => "Producto"
        };

    private static string FormatScore(decimal value) =>
        value.ToString("0.##", System.Globalization.CultureInfo.GetCultureInfo("es-CO"));
}
