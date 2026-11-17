
using System;
using System.Linq;
using Agropasto.Caches;
using Backend.Transferencias;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Backend.Services
{
    public class RelatorioPdfService
    {
        public byte[] GerarPdf(
            AnaliseQuimica analise,
            Interpretacao interpretacao,
            RecomendacaoAdubacaoPdf recomendacao,
            List<FertilizantePdfDto> fertilizantes,
            CorrecaoSolo correcaoSolo)
        {
            if (analise == null)
                throw new ArgumentNullException(nameof(analise));

            if (interpretacao == null)
                throw new ArgumentNullException(nameof(interpretacao));

            if (recomendacao == null)
                throw new ArgumentNullException(nameof(recomendacao));

            if (fertilizantes == null)
                throw new ArgumentNullException(nameof(fertilizantes));

            if (correcaoSolo == null)
                throw new ArgumentNullException(nameof(correcaoSolo));

            var data = DateTime.Now;

            var documento = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(35);

                    page.DefaultTextStyle(
                        x => x.FontSize(10));

                    // =================================================
                    // CABEÇALHO
                    // =================================================

                    page.Header()
                        .Column(header =>
                        {
                            header.Item()
                                .Row(row =>
                                {
                                    row.RelativeItem()
                                        .Column(col =>
                                        {
                                            col.Item()
                                                .Text("AGROPASTO")
                                                .Bold()
                                                .FontSize(22)
                                                .FontColor(Colors.Green.Medium);

                                            col.Item()
                                                .Text(
                                                    "Correção de Solo e Adubação de Pastagens")
                                                .FontSize(10);
                                        });

                                    row.ConstantItem(120)
                                        .AlignRight()
                                        .Text(data.ToString("dd/MM/yyyy"))
                                        .FontSize(9);
                                });

                            header.Item()
                                .PaddingTop(8)
                                .LineHorizontal(1);
                        });

                    // =================================================
                    // CONTEÚDO
                    // =================================================

                    page.Content()
                        .PaddingTop(15)
                        .Column(content =>
                        {
                            content.Spacing(15);

                            // =================================================
                            // IDENTIFICAÇÃO
                            // =================================================

                            content.Item()
                                .Text("IDENTIFICAÇÃO")
                                .Bold()
                                .FontSize(14);

                            content.Item()
                                .Border(1)
                                .Padding(10)
                                .Column(col =>
                                {
                                    col.Spacing(5);

                                    col.Item()
                                        .Text($"Cliente: {analise.cliente}");

                                    col.Item()
                                        .Text($"Propriedade: {analise.Propriedade}");

                                    col.Item()
                                        .Text($"Área: {analise.area:N2} ha");

                                    col.Item()
                                        .Text($"Forrageira: {recomendacao.forrageira}");

                                    col.Item()
                                        .Text($"Classe: {recomendacao.grupo}");

                                    col.Item()
                                        .Text($"Exigência: {recomendacao.exigencia}");

                                    col.Item()
                                        .Text($"Tipo de Plantio: {recomendacao.sistema}");
                                });

                            // =================================================
                            // INTERPRETAÇÃO DA ANÁLISE
                            // =================================================

                            content.Item()
                                .Text("INTERPRETAÇÃO DA ANÁLISE")
                                .Bold()
                                .FontSize(14);

                            content.Item()
                                .Table(table =>
                                {
                                    table.ColumnsDefinition(columns =>
                                    {
                                        columns.RelativeColumn(1.2f);
                                        columns.RelativeColumn(0.8f);
                                        columns.RelativeColumn(2.5f);
                                    });

                                    table.Header(header =>
                                    {
                                        header.Cell()
                                            .Element(CabecalhoTabela)
                                            .Text("Parâmetros");

                                        header.Cell()
                                            .Element(CabecalhoTabela)
                                            .Text("Dados");

                                        header.Cell()
                                            .Element(CabecalhoTabela)
                                            .Text("Interpretação");
                                    });

                                    AdicionarLinha(table, "Textura",
                                        interpretacao.Textura, "");

                                    AdicionarLinha(table, "Potássio (K)",
                                        interpretacao.K.ToString("N2"),
                                        interpretacao.K_Interpretacao);

                                    AdicionarLinha(table, "CTC pH 7",
                                        interpretacao.CTCTpH7.ToString("N2"),
                                        interpretacao.CTCTpH7_Interpretacao);

                                    AdicionarLinha(table, "Ca + Mg",
                                        interpretacao.CaMg.ToString("N2"),
                                        interpretacao.CaMg_Interpretacao);

                                    AdicionarLinha(table, "Saturação por bases (V%)",
                                        interpretacao.V.ToString("N2") + "%",
                                        interpretacao.V_Interpretacao);

                                    AdicionarLinha(table, "Saturação por Al (m%)",
                                        interpretacao.M.ToString("N2") + "%",
                                        interpretacao.M_Interpretacao);

                                    AdicionarLinha(table, "Matéria orgânica",
                                        interpretacao.MO.ToString("N2"),
                                        interpretacao.MO_Interpretacao);

                                    AdicionarLinha(table, "pH",
                                        interpretacao.PH.ToString("N2"),
                                        interpretacao.PH_Interpretacao);

                                    AdicionarLinha(table, "P - Irrigado",
                                        interpretacao.P_Irrigado.ToString("N2"),
                                        interpretacao.P_Irrigado_Interpretacao);

                                    AdicionarLinha(table, "P - Sequeiro",
                                        interpretacao.P_Sequeiro.ToString("N2"),
                                        interpretacao.P_Sequeiro_Interpretacao);

                                    AdicionarLinha(table, "Enxofre (S)",
                                        interpretacao.S.ToString("N2"),
                                        interpretacao.S_Interpretacao);

                                    AdicionarLinha(table, "Boro (B)",
                                        interpretacao.B.ToString("N2"),
                                        interpretacao.B_Interpretacao);

                                    AdicionarLinha(table, "Cobre (Cu)",
                                        interpretacao.Cu.ToString("N2"),
                                        interpretacao.Cu_Interpretacao);

                                    AdicionarLinha(table, "Manganês (Mn)",
                                        interpretacao.Mn.ToString("N2"),
                                        interpretacao.Mn_Interpretacao);

                                    AdicionarLinha(table, "Zinco (Zn)",
                                        interpretacao.Zn.ToString("N2"),
                                        interpretacao.Zn_Interpretacao);
                                });

                            // =================================================
                            // NOVA PÁGINA
                            // =================================================

                            content.Item().PageBreak();

                            // =================================================
                            // CORREÇÃO DO SOLO
                            // =================================================

                            content.Item()
                                .Text("CORREÇÃO DO SOLO")
                                .Bold()
                                .FontSize(14);

                            content.Item()
                                .Border(1)
                                .Padding(10)
                                .Column(col =>
                                {
                                    col.Spacing(6);

                                    col.Item().Text(text =>
                                    {
                                        text.Span(
                                            "Saturação por bases desejada: ").Bold();

                                        text.Span(
                                            $"{correcaoSolo.saturacao_desejada:N2}%");
                                    });

                                    col.Item().Text(text =>
                                    {
                                        text.Span("PRNT: ").Bold();

                                        text.Span(
                                            $"{correcaoSolo.prnt:N2}%");
                                    });

                                    col.Item().Text(text =>
                                    {
                                        text.Span(
                                            "Necessidade de calagem (t/área): ").Bold();

                                        text.Span(
                                            $"{correcaoSolo.necessidade_calagem_total:N2}");
                                    });

                                    col.Item().Text(text =>
                                    {
                                        text.Span(
                                            "Necessidade de gessagem (kg/área): ").Bold();

                                        text.Span(
                                            $"{correcaoSolo.necessidade_gessagem_total:N2}");
                                    });
                                });

                            // =================================================
                            // RECOMENDAÇÃO DE ADUBAÇÃO
                            // =================================================

                            content.Item()
                                .Text("QUANTIDADE NUTRICIONAL ATINGIDA")
                                .Bold()
                                .FontSize(14);

                            content.Item()
                                .Table(table =>
                                {
                                    table.ColumnsDefinition(columns =>
                                    {
                                        columns.RelativeColumn();
                                        columns.RelativeColumn();
                                        columns.RelativeColumn();
                                        columns.RelativeColumn();
                                    });

                                    table.Header(header =>
                                    {
                                        header.Cell()
                                            .Element(CabecalhoTabela)
                                            .Text("Nitrogênio (kg)");

                                        header.Cell()
                                            .Element(CabecalhoTabela)
                                            .Text("Fósforo (kg)");

                                        header.Cell()
                                            .Element(CabecalhoTabela)
                                            .Text("Potássio (kg)");

                                        header.Cell()
                                            .Element(CabecalhoTabela)
                                            .Text("Enxofre (kg)");
                                    });

                                    table.Cell()
                                        .Element(CelulaTabela)
                                        .Text(recomendacao.nitrogenio.ToString("N2"));

                                    table.Cell()
                                        .Element(CelulaTabela)
                                        .Text(recomendacao.fosforo.ToString("N2"));

                                    table.Cell()
                                        .Element(CelulaTabela)
                                        .Text(recomendacao.potassio.ToString("N2"));

                                    table.Cell()
                                        .Element(CelulaTabela)
                                        .Text(recomendacao.enxofre.ToString("N2"));
                                });

                            // =================================================
                            // FERTILIZANTES UTILIZADOS
                            // =================================================

                            content.Item()
                                .Text("FERTILIZANTES UTILIZADOS")
                                .Bold()
                                .FontSize(14);

                            content.Item()
                                .Table(table =>
                                {
                                    table.ColumnsDefinition(columns =>
                                    {
                                        columns.RelativeColumn(2.5f);
                                        columns.RelativeColumn(1);
                                        columns.RelativeColumn(1);
                                        columns.RelativeColumn(1);
                                    });

                                    table.Header(header =>
                                    {
                                        header.Cell()
                                            .Element(CabecalhoTabela)
                                            .Text("Fertilizantes");

                                        header.Cell()
                                            .Element(CabecalhoTabela)
                                            .Text("Quantidade (kg)");

                                        header.Cell()
                                            .Element(CabecalhoTabela)
                                            .Text("Preço/kg");

                                        header.Cell()
                                            .Element(CabecalhoTabela)
                                            .Text("Custo (R$)");
                                    });

                                    foreach (var fertilizante in fertilizantes)
                                    {
                                        table.Cell()
                                            .Element(CelulaTabela)
                                            .Text(fertilizante.Nome);

                                        table.Cell()
                                            .Element(CelulaTabela)
                                            .Text(fertilizante.Quantidade.ToString("N2"));

                                        table.Cell()
                                            .Element(CelulaTabela)
                                            .Text($"R$ {fertilizante.Preco:N2}");

                                        table.Cell()
                                            .Element(CelulaTabela)
                                            .Text($"R$ {fertilizante.Custo:N2}");
                                    }
                                });

                            // =================================================
                            // CUSTO TOTAL
                            // =================================================

                            var custoTotal =
                                fertilizantes.Sum(x => x.Custo);

                            content.Item()
                                .AlignRight()
                                .Text($"Custo total: R$ {custoTotal:N2}")
                                .Bold()
                                .FontSize(13);
                        });

                    // =================================================
                    // RODAPÉ
                    // =================================================

                    page.Footer()
                        .AlignCenter()
                        .Text(text =>
                        {
                            text.Span(
                                "Correção de Solo e Adubação de Pastagens • ");

                            text.CurrentPageNumber();
                        });
                });
            });

            return documento.GeneratePdf();
        }

        // =========================================================
        // LINHA DA TABELA
        // =========================================================

        private static void AdicionarLinha(
            TableDescriptor table,
            string parametro,
            string valor,
            string? interpretacao)
        {
            table.Cell()
                .Element(CelulaTabela)
                .Text(parametro);

            table.Cell()
                .Element(CelulaTabela)
                .Text(valor);

            table.Cell()
                .Element(CelulaTabela)
                .Text(interpretacao ?? "");
        }

        // =========================================================
        // ESTILO DO CABEÇALHO
        // =========================================================

        private static IContainer CabecalhoTabela(
            IContainer container)
        {
            return container
                .Background(Colors.Green.Medium)
                .Border(1)
                .Padding(5)
                .DefaultTextStyle(x => x.Bold());
        }

        // =========================================================
        // ESTILO DAS CÉLULAS
        // =========================================================

        private static IContainer CelulaTabela(
            IContainer container)
        {
            return container
                .Border(1)
                .Padding(5);
        }
    }
}
