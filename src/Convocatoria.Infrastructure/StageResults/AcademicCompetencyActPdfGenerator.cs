using System.Globalization;
using Convocatoria.Application.StageResults;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Fonts;

namespace Convocatoria.Infrastructure.StageResults;

internal static class AcademicCompetencyActPdfGenerator
{
    private static readonly CultureInfo ColombianCulture = CultureInfo.GetCultureInfo("es-CO");

    static AcademicCompetencyActPdfGenerator()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(
                "La generación del acta está configurada para Windows/IIS.");
        }
        GlobalFontSettings.UseWindowsFontsUnderWindows = true;
    }

    public static byte[] Generate(
        AcademicCompetencyWorkspaceDto workspace,
        AcademicCompetencyEvaluationDto evaluation,
        string institutionalLogoPath) => GenerateDocument(workspace, evaluation, institutionalLogoPath, individualFormat: true);

    private static byte[] GenerateDocument(
        AcademicCompetencyWorkspaceDto workspace,
        AcademicCompetencyEvaluationDto evaluation,
        string institutionalLogoPath,
        bool individualFormat)
    {
        var document = new Document();
        document.Info.Title = "Formato prueba de competencias académicas";
        var normal = document.Styles[StyleNames.Normal]!;
        normal.Font.Name = "Arial";
        normal.Font.Size = 8;

        AddEvaluationPageOne(document, workspace, evaluation, institutionalLogoPath, individualFormat);
        AddEvaluationPageTwo(document, workspace, evaluation, institutionalLogoPath, individualFormat);
        AddEvaluationPageThree(document, workspace, evaluation, institutionalLogoPath, individualFormat);
        if (!individualFormat)
        {
            AddRubricPage(document, workspace.Rubric.Items.OrderBy(item => item.Order).Take(2).ToArray(), 1, institutionalLogoPath);
            AddRubricPage(document, workspace.Rubric.Items.OrderBy(item => item.Order).Skip(2).Take(3).ToArray(), 2, institutionalLogoPath);
            AddRubricPage(document, workspace.Rubric.Items.OrderBy(item => item.Order).Skip(5).ToArray(), 3, institutionalLogoPath);
        }

        var renderer = new PdfDocumentRenderer { Document = document };
        renderer.PdfDocument.ViewerPreferences.FitWindow = true;
        renderer.RenderDocument();
        using var output = new MemoryStream();
        renderer.PdfDocument.Save(output, closeStream: false);
        return output.ToArray();
    }

    public static byte[] GenerateConsolidated(
        AcademicCompetencyWorkspaceDto workspace,
        AcademicCompetencyConsolidationDto consolidation,
        IReadOnlyCollection<AcademicEvaluatorSummaryDto> evaluators,
        string institutionalLogoPath)
    {
        var evaluatorList = string.Join("\n", evaluators
            .OrderBy(item => item.Name)
            .Select(item => $"{item.Name} - {item.Identification}"));
        var evaluation = new AcademicCompetencyEvaluationDto(
            0,
            string.Join(", ", evaluators.Select(item => item.Identification)),
            evaluatorList,
            $"Resultado consolidado de {consolidation.EvaluatorCount} evaluador(es).",
            consolidation.Items.Select(item => new AcademicCompetencySelectionDto(
                item.ItemCode,
                string.Empty,
                item.AverageScore,
                item.AverageWeightedScore)).ToArray(),
            consolidation.TotalScore,
            consolidation.Decision,
            null,
            consolidation.ConsolidatedAt);
        return Generate(workspace, evaluation, institutionalLogoPath);
    }

    private static void AddEvaluationPageOne(
        Document document,
        AcademicCompetencyWorkspaceDto workspace,
        AcademicCompetencyEvaluationDto evaluation,
        string logoPath,
        bool individualFormat)
    {
        var section = AddSection(document);
        AddInstitutionalHeader(section, logoPath, "FORMATO PRUEBA DE COMPETENCIAS ACADÉMICAS");
        AddBoxTitle(section,
            "VICERRECTORÍA DE DOCENCIA\nFORMATO DE CALIFICACIÓN DE LA PRUEBA DE COMPETENCIAS ACADÉMICAS");
        AddApplicantData(section, workspace, individualFormat);

        var instructions = section.AddParagraph();
        instructions.Format.SpaceBefore = Unit.FromCentimeter(0.28);
        instructions.Format.SpaceAfter = Unit.FromCentimeter(0.25);
        instructions.Format.Font.Size = 8.3;
        instructions.AddFormattedText("INSTRUCCIONES: ", TextFormat.Bold);
        instructions.AddText(
            "Lea cuidadosamente cada competencia y marque la calificación de acuerdo con los niveles de ejecución "
            + "(inferior, medio y superior) en el recuadro calificación obtenida. Tenga en cuenta que 100 es el valor "
            + "más alto y 40 el valor más bajo.\nEste formato debe ser diligenciado y firmado por el evaluador "
            + "correspondiente.\nLa calificación total obtenida por el participante es la ponderación de las "
            + "calificaciones asignadas por cada evaluador.");

        if (individualFormat)
        {
            var requirements = section.AddParagraph(
                $"PUNTAJE MÍNIMO EXIGIBLE: {FormatScore(workspace.Rubric.MinimumScore)}/100\nVALOR PORCENTUAL: 40%");
            requirements.Format.Font.Bold = true;
            requirements.Format.Font.Size = 9;
            requirements.Format.SpaceAfter = Unit.FromCentimeter(0.3);
        }

        AddEvaluationTable(
            section,
            workspace.Rubric.Items.OrderBy(item => item.Order).Take(2).ToArray(),
            evaluation,
            includeHeader: true,
            includeEssentialHeading: true,
            includeSecondaryHeading: true,
            individualFormat: individualFormat);
    }

    private static void AddEvaluationPageTwo(
        Document document,
        AcademicCompetencyWorkspaceDto workspace,
        AcademicCompetencyEvaluationDto evaluation,
        string logoPath,
        bool individualFormat)
    {
        var section = AddSection(document);
        if (individualFormat) AddSmallLogo(section, logoPath);
        var continuation = section.AddParagraph();
        continuation.Format.SpaceAfter = Unit.FromCentimeter(0.25);
        AddEvaluationTable(
            section,
            workspace.Rubric.Items.OrderBy(item => item.Order).Skip(2).ToArray(),
            evaluation,
            includeHeader: false,
            includeEssentialHeading: false,
            includeSecondaryHeading: individualFormat,
            individualFormat: individualFormat);
        if (individualFormat) AddEvaluatorTotal(section, evaluation, includeSignatureLine: true);
    }

    private static void AddEvaluationPageThree(
        Document document,
        AcademicCompetencyWorkspaceDto workspace,
        AcademicCompetencyEvaluationDto evaluation,
        string logoPath,
        bool individualFormat)
    {
        var section = AddSection(document);
        AddSmallLogo(section, logoPath);
        if (!individualFormat) AddEvaluatorTotal(section, evaluation);

        var result = section.AddParagraph();
        result.Format.SpaceBefore = Unit.FromCentimeter(0.85);
        result.Format.SpaceAfter = Unit.FromCentimeter(0.35);
        result.Format.Font.Size = 10;
        if (individualFormat)
        {
            result.Format.TabStops.AddTabStop(Unit.FromCentimeter(4));
            result.Format.TabStops.AddTabStop(Unit.FromCentimeter(6));
            result.AddFormattedText("APROBADO:", TextFormat.Bold);
            result.AddTab();
            result.AddText(evaluation.Decision == StageDecisions.Admitted ? "SÍ   X" : "SÍ   ___");
            result.AddTab();
            result.AddText(evaluation.Decision == StageDecisions.Admitted ? "NO   ___" : "NO   X");
        }
        else
        {
            result.AddFormattedText("ELEGIBLE:     ", TextFormat.Bold);
            result.AddText(evaluation.Decision == StageDecisions.Admitted ? "SÍ   X       NO   ___" : "SÍ   ___     NO   X");
        }

        var observation = section.AddParagraph();
        observation.Format.Font.Size = 9.5;
        observation.AddFormattedText("OBSERVACIONES: ", TextFormat.Bold);
        observation.AddText(string.IsNullOrWhiteSpace(evaluation.Observation)
            ? "________________________________________________________________________________"
            : evaluation.Observation);
        observation.AddLineBreak();
        observation.AddText("________________________________________________________________________________________");
        observation.AddLineBreak();
        observation.AddText("________________________________________________________________________________________");

        var signaturesTitle = section.AddParagraph("FIRMAS COMISIÓN DE REVISIÓN:");
        signaturesTitle.Format.Font.Bold = true;
        signaturesTitle.Format.Font.Size = 10;
        signaturesTitle.Format.SpaceBefore = Unit.FromCentimeter(0.2);
        signaturesTitle.Format.SpaceAfter = Unit.FromCentimeter(0.7);
        AddReviewSignatures(section, individualFormat);
    }

    private static void AddEvaluatorTotal(Section section, AcademicCompetencyEvaluationDto evaluation, bool includeSignatureLine = false)
    {
        var total = section.AddTable();
        total.Borders.Width = Unit.FromPoint(0.65);
        total.AddColumn(Unit.FromCentimeter(5.5));
        total.AddColumn(Unit.FromCentimeter(7.6));
        total.AddColumn(Unit.FromCentimeter(2.6));
        total.AddColumn(Unit.FromCentimeter(3.4));
        var row = total.AddRow();
        var evaluatorLines = Math.Max(1, evaluation.EvaluatorName.Count(character => character == '\n') + 1);
        row.Height = Unit.FromCentimeter(1.65 + (evaluatorLines - 1) * 0.45);
        row.HeightRule = RowHeightRule.AtLeast;
        row.VerticalAlignment = VerticalAlignment.Center;
        AddCell(row.Cells[0], "NOMBRE Y FIRMA DEL\nEVALUADOR", true, 9.5);
        AddCell(row.Cells[1], includeSignatureLine ? evaluation.EvaluatorName + "\n\n_______________________________" : evaluation.EvaluatorName, false, 9);
        AddCell(row.Cells[2], "CALIFICACIÓN TOTAL", true, 9.5);
        AddCell(row.Cells[3], FormatScore(evaluation.TotalScore), true, 11);
    }

    private static void AddRubricPage(
        Document document,
        IReadOnlyCollection<AcademicCompetencyItemDto> items,
        int pageNumber,
        string logoPath)
    {
        var section = AddSection(document);
        if (pageNumber == 1)
        {
            var title = section.AddParagraph("RÚBRICA PRUEBA DE COMPETENCIAS ACADÉMICAS");
            title.Format.Alignment = ParagraphAlignment.Center;
            title.Format.Font.Size = 13;
            title.Format.Font.Bold = true;
            title.Format.SpaceAfter = Unit.FromCentimeter(0.22);
            AddBoxTitle(section, "VICERRECTORÍA DE DOCENCIA\nRÚBRICA PRUEBA DE COMPETENCIAS ACADÉMICAS");
        }
        else if (pageNumber == 2)
        {
            if (File.Exists(logoPath))
            {
                AddSmallLogo(section, logoPath);
            }
            else
            {
                var spacer = section.AddParagraph();
                spacer.Format.SpaceAfter = Unit.FromCentimeter(0.45);
            }
        }
        else
        {
            var spacer = section.AddParagraph();
            spacer.Format.SpaceAfter = Unit.FromCentimeter(0.45);
        }

        var table = section.AddTable();
        table.Borders.Width = Unit.FromPoint(0.55);
        table.AddColumn(Unit.FromCentimeter(6.65));
        table.AddColumn(Unit.FromCentimeter(3.55));
        table.AddColumn(Unit.FromCentimeter(8.9));
        if (pageNumber == 1)
        {
            var header = table.AddRow();
            header.Height = Unit.FromCentimeter(0.85);
            header.VerticalAlignment = VerticalAlignment.Center;
            AddCell(header.Cells[0], "COMPETENCIAS", true, 9);
            AddCell(header.Cells[1], "NIVELES DE\nEJECUCIÓN", true, 9);
            AddCell(header.Cells[2], "DESCRIPCIÓN", true, 9);
        }

        string? currentType = null;
        foreach (var item in items)
        {
            if (item.Type != currentType)
            {
                var group = table.AddRow();
                group.Cells[0].MergeRight = 2;
                AddCell(group.Cells[0], item.Type == "ESENCIAL"
                    ? "COMPETENCIAS ESENCIALES"
                    : "COMPETENCIAS SECUNDARIAS", true, 8.5);
                currentType = item.Type;
            }

            for (var index = 0; index < item.Levels.Count; index++)
            {
                var level = item.Levels.ElementAt(index);
                var row = table.AddRow();
                row.VerticalAlignment = VerticalAlignment.Center;
                row.Height = Unit.FromCentimeter(RubricRowHeight(pageNumber, items.Count));
                row.HeightRule = RowHeightRule.AtLeast;
                if (index == 0)
                {
                    row.Cells[0].MergeDown = item.Levels.Count - 1;
                    var competency = row.Cells[0].AddParagraph();
                    competency.Format.Font.Size = 7.5;
                    competency.Format.Alignment = ParagraphAlignment.Justify;
                    competency.AddFormattedText(item.Name + ": ", TextFormat.Bold);
                    competency.AddText(item.Description);
                }
                AddCell(row.Cells[1], $"{level.Name.ToUpperInvariant()}\n({level.Value})", true, 8.2);
                AddCell(row.Cells[2], level.Description, false, 7.25, justified: true);
            }
        }
    }

    private static Section AddSection(Document document)
    {
        var section = document.AddSection();
        section.PageSetup.PageFormat = PageFormat.Letter;
        section.PageSetup.Orientation = Orientation.Portrait;
        section.PageSetup.TopMargin = Unit.FromCentimeter(0.65);
        section.PageSetup.BottomMargin = Unit.FromCentimeter(0.65);
        section.PageSetup.LeftMargin = Unit.FromCentimeter(1.0);
        section.PageSetup.RightMargin = Unit.FromCentimeter(1.0);
        return section;
    }

    private static void AddInstitutionalHeader(Section section, string logoPath, string titleText)
    {
        AddSmallLogo(section, logoPath);
        var title = section.AddParagraph(titleText);
        title.Format.Alignment = ParagraphAlignment.Center;
        title.Format.Font.Size = 13.5;
        title.Format.Font.Bold = true;
        title.Format.SpaceAfter = Unit.FromCentimeter(0.3);
    }

    private static void AddSmallLogo(Section section, string logoPath)
    {
        var logo = section.AddParagraph();
        logo.Format.Alignment = ParagraphAlignment.Center;
        logo.Format.SpaceAfter = Unit.FromCentimeter(0.15);
        var image = logo.AddImage(logoPath);
        image.LockAspectRatio = true;
        image.Width = Unit.FromCentimeter(3.8);
    }

    private static void AddBoxTitle(Section section, string text)
    {
        var table = section.AddTable();
        table.Borders.Width = Unit.FromPoint(0.65);
        table.AddColumn(Unit.FromCentimeter(19.1));
        var row = table.AddRow();
        row.Height = Unit.FromCentimeter(1.0);
        row.HeightRule = RowHeightRule.Exactly;
        row.VerticalAlignment = VerticalAlignment.Center;
        AddCell(row.Cells[0], text, true, 10.5);
        var space = section.AddParagraph();
        space.Format.SpaceAfter = Unit.FromCentimeter(0.22);
    }

    private static void AddApplicantData(Section section, AcademicCompetencyWorkspaceDto workspace, bool individualFormat)
    {
        var table = section.AddTable();
        table.Borders.Width = Unit.FromPoint(0.55);
        table.AddColumn(Unit.FromCentimeter(6.0));
        table.AddColumn(Unit.FromCentimeter(13.1));
        AddDataRow(table, individualFormat ? "FACULTAD" : "FACULTAD O INSTITUTO", workspace.Faculty);
        AddDataRow(table, "PROGRAMA", workspace.Program);
        AddDataRow(table, "NOMBRE DEL ASPIRANTE", workspace.ApplicantName);
        AddDataRow(table, "IDENTIFICACIÓN", workspace.Identification);
        AddDataRow(table, "CÓDIGO DEL PERFIL", workspace.ProfileCode);
        if (individualFormat) AddDataRow(table, "CÓDIGO DE REGISTRO", workspace.RegistrationCode);
    }

    private static void AddDataRow(Table table, string label, string value)
    {
        var row = table.AddRow();
        row.Height = Unit.FromCentimeter(0.46);
        row.HeightRule = RowHeightRule.Exactly;
        row.VerticalAlignment = VerticalAlignment.Center;
        AddCell(row.Cells[0], label, true, 8.5, left: true);
        AddCell(row.Cells[1], value, false, 8.5);
    }

    private static void AddEvaluationTable(
        Section section,
        IReadOnlyCollection<AcademicCompetencyItemDto> items,
        AcademicCompetencyEvaluationDto evaluation,
        bool includeHeader,
        bool includeEssentialHeading,
        bool includeSecondaryHeading,
        bool individualFormat)
    {
        var selections = evaluation.Selections.ToDictionary(item => item.ItemCode);
        var table = section.AddTable();
        table.Borders.Width = Unit.FromPoint(0.55);
        var widths = individualFormat
            ? new[] { 1.0, 5.05, 1.35, 1.35, 1.35, 2.25, 2.3, 4.45 }
            : new[] { 1.0, 4.05, 1.35, 1.35, 1.35, 2.25, 2.3, 3.45 };
        foreach (var width in widths) table.AddColumn(Unit.FromCentimeter(width));
        if (includeHeader)
        {
            if (individualFormat)
            {
                var levelsHeading = table.AddRow();
                levelsHeading.Cells[0].MergeRight = 1;
                levelsHeading.Cells[2].MergeRight = 2;
                levelsHeading.Cells[5].MergeRight = 2;
                AddCell(levelsHeading.Cells[2], "NIVELES DE EJECUCIÓN", true, 7.4);
                levelsHeading.KeepWith = 1;
            }
            var header = table.AddRow();
            header.Height = Unit.FromCentimeter(1.3);
            header.HeightRule = RowHeightRule.Exactly;
            header.VerticalAlignment = VerticalAlignment.Center;
            var labels = new[]
            {
                "No.", "COMPETENCIAS\nA EVALUAR", "INFERIOR", "MEDIO", "SUPERIOR",
                "CALIFICACIÓN\nOBTENIDA", "PESO\nPORCENTUAL", "CALIFICACIÓN\nPONDERADA"
            };
            for (var i = 0; i < labels.Length; i++) AddCell(header.Cells[i], labels[i], true, 7.4);
            if (individualFormat) header.KeepWith = 2;
        }

        string? currentType = null;
        foreach (var item in items)
        {
            if (item.Type != currentType
                && (item.Type == "ESENCIAL" ? includeEssentialHeading : includeSecondaryHeading))
            {
                var heading = table.AddRow();
                if (individualFormat) heading.KeepWith = 1;
                heading.Cells[0].MergeRight = widths.Length - 1;
                AddCell(heading.Cells[0], item.Type == "ESENCIAL"
                    ? "COMPETENCIAS ESENCIALES A EVALUAR"
                    : "COMPETENCIAS SECUNDARIAS A EVALUAR", true, 7.8, left: true);
            }
            currentType = item.Type;
            var selection = selections[item.Code];
            var row = table.AddRow();
            row.Height = Unit.FromCentimeter(item.Type == "ESENCIAL" ? 3.4 : 2.65);
            row.HeightRule = RowHeightRule.AtLeast;
            row.VerticalAlignment = VerticalAlignment.Center;
            AddCell(row.Cells[0], item.Order.ToString(ColombianCulture), true, 8.5);
            var description = row.Cells[1].AddParagraph();
            description.Format.Font.Size = 7.5;
            description.Format.Alignment = ParagraphAlignment.Justify;
            description.AddFormattedText(item.Name + ": ", TextFormat.Bold);
            description.AddText(item.Description);
            AddCell(row.Cells[2], item.Levels.ElementAt(0).Value.ToString(ColombianCulture), true, 8.5);
            AddCell(row.Cells[3], item.Levels.ElementAt(1).Value.ToString(ColombianCulture), true, 8.5);
            AddCell(row.Cells[4], item.Levels.ElementAt(2).Value.ToString(ColombianCulture), true, 8.5);
            AddCell(row.Cells[5], FormatScore(selection.Score), true, 9);
            AddCell(row.Cells[6], FormatScore(item.Weight), true, 8.5);
            AddCell(row.Cells[7], FormatScore(selection.WeightedScore), true, 9);
        }
    }

    private static void AddReviewSignatures(Section section, bool includeNames)
    {
        var table = section.AddTable();
        table.AddColumn(Unit.FromCentimeter(5.5));
        table.AddColumn(Unit.FromCentimeter(0.85));
        table.AddColumn(Unit.FromCentimeter(5.5));
        table.AddColumn(Unit.FromCentimeter(0.85));
        table.AddColumn(Unit.FromCentimeter(5.5));
        AddSignatureRow(table, "Miembro de comisión", "Miembro de comisión", "Miembro de comisión", includeNames);
        AddSignatureRow(table, "Miembro de comisión", "Miembro de comisión", "Delegado central", includeNames);
    }

    private static void AddSignatureRow(Table table, string first, string second, string third, bool includeNames)
    {
        var line = table.AddRow();
        line.Height = Unit.FromCentimeter(0.8);
        line.Cells[0].Borders.Bottom.Width = Unit.FromPoint(0.65);
        line.Cells[2].Borders.Bottom.Width = Unit.FromPoint(0.65);
        line.Cells[4].Borders.Bottom.Width = Unit.FromPoint(0.65);
        if (includeNames)
        {
            var names = table.AddRow();
            foreach (var index in new[] { 0, 2, 4 }) AddCell(names.Cells[index], "Nombre:", false, 8, left: true);
        }
        var labels = table.AddRow();
        labels.Height = Unit.FromCentimeter(0.6);
        AddCell(labels.Cells[0], first, false, 8, left: includeNames);
        AddCell(labels.Cells[2], second, false, 8, left: includeNames);
        AddCell(labels.Cells[4], third, false, 8, left: includeNames);
        var space = table.AddRow();
        space.Height = Unit.FromCentimeter(0.45);
    }

    private static void AddCell(
        Cell cell,
        string text,
        bool bold,
        double size,
        bool justified = false,
        bool left = false)
    {
        var paragraph = cell.AddParagraph(text);
        paragraph.Format.Font.Bold = bold;
        paragraph.Format.Font.Size = size;
        paragraph.Format.Alignment = justified
            ? ParagraphAlignment.Justify
            : left ? ParagraphAlignment.Left : ParagraphAlignment.Center;
        paragraph.Format.LeftIndent = Unit.FromPoint(1.5);
        paragraph.Format.RightIndent = Unit.FromPoint(1.5);
    }

    private static double RubricRowHeight(int page, int itemCount) => page switch
    {
        1 => 1.52,
        2 when itemCount >= 3 => 1.15,
        _ => 1.5
    };

    private static string FormatScore(decimal value) => value.ToString("0.##", ColombianCulture);
}
