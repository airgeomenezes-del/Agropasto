
using System;
using System.Linq;
using Agropasto.Caches;
using Backend.Transferencias;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Backend.Services
{
    public class RelatorioAdubacaoAnualPdfService
    {
        public byte[] GerarPdf(
            AnaliseQuimica analise,
            Interpretacao interpretacao,
            RelatorioAdubacaoAnualPdfRequest dados,
            CorrecaoSolo? correcaoSolo)
        {
            if (analise == null)
                throw new ArgumentNullException(nameof(analise));

            if (interpretacao == null)
                throw new ArgumentNullException(nameof(interpretacao));

            if (dados == null)
                throw new ArgumentNullException(nameof(dados));

            var data = DateTime.Now;
            var fases = dados.Fases ?? new();

            // =====================================================
            // FASES COM STATUS ÓTIMO
            // =====================================================

            var fasesCalculadas = fases
                .Where(f =>
                    f != null &&
                    !string.IsNullOrWhiteSpace(f.Status) &&
                    (
                        f.Status.Equals(
                            "Optimal",
                            StringComparison.OrdinalIgnoreCase) ||

                        f.Status.Equals(
                            "Ótimo",
                            StringComparison.OrdinalIgnoreCase) ||

                        f.Status.Equals(
                            "Otimo",
                            StringComparison.OrdinalIgnoreCase)
                    ))
                .ToList();

            // =====================================================
            // AGRUPAR FERTILIZANTES DAS FASES ÓTIMAS
            // =====================================================

            var totalFertilizantes = fasesCalculadas
                .Where(f => f.Fertilizantes != null)
                .SelectMany(f => f.Fertilizantes)
                .Where(f => f != null)
                .GroupBy(
                    f => f.Nome ?? "",
                    StringComparer.OrdinalIgnoreCase)
                .Select(g => new
                {
                    Nome = g.Key,
                    Quantidade = g.Sum(x => x.QuantidadeKgArea),
                    Custo = g.Sum(x => x.CustoTotalArea)
                })
                .ToList();

            var custoTotal = fasesCalculadas.Sum(
                f => f.CustoTotalArea);

            // =====================================================
            // DOCUMENTO PDF
            // =====================================================

            var documento = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(35);

                    page.DefaultTextStyle(
                        x => x.FontSize(9));

                    // =================================================
                    // CABEÇALHO
                    // =================================================

                    page.Header().Column(header =>
                    {
                        header.Item().Row(row =>
                        {
                            row.RelativeItem().Column(col =>
                            {
                                col.Item()
                                    .Text("AGROPASTO")
                                    .Bold()
                                    .FontSize(22)
                                    .FontColor(Colors.Green.Medium);

                                col.Item()
                                    .Text("Adubação de Culturas Anuais")
                                    .FontSize(10);
                            });

                            row.ConstantItem(100)
                                .AlignRight()
                                .Text(data.ToString("dd/MM/yyyy"));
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
                            content.Spacing(12);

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
                                    col.Spacing(4);

                                    col.Item().Text(text =>
                                    {
                                        text.Span("Cliente: ").Bold();
                                        text.Span(analise.cliente ?? "");
                                    });

                                    col.Item().Text(text =>
                                    {
                                        text.Span("Propriedade: ").Bold();
                                        text.Span(analise.Propriedade ?? "");
                                    });

                                    col.Item().Text(
                                        $"Área da análise: {analise.area:N2} ha");

                                    col.Item().Text(text =>
                                    {
                                        text.Span("Cultura: ").Bold();
                                        text.Span(dados.Cultura ?? "");
                                    });

                                    if (dados.CulturaAnualId != 6)
                                    {
                                        col.Item().Text(
                                            $"Produtividade esperada: " +
                                            $"{dados.ProdutividadeTonHa:N2} t/ha");
                                    }

                                    col.Item().Text(
                                        $"Sistema de cultivo: " +
                                        $"{(dados.PlantioDireto ? "Plantio direto" : "Plantio convencional")}");

                                    col.Item().Text(
                                        $"Irrigação: {(dados.Irrigado ? "Sim" : "Não")}");
                                });

                            // =================================================
                            // INTERPRETAÇÃO DA ANÁLISE DE SOLO
                            // =================================================

                            content.Item()
                                .Text("INTERPRETAÇÃO DA ANÁLISE DE SOLO")
                                .Bold()
                                .FontSize(14);

                            content.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(1.7f);
                                    columns.RelativeColumn(1);
                                    columns.RelativeColumn(2);
                                });

                                table.Header(header =>
                                {
                                    header.Cell()
                                        .Element(Cabecalho)
                                        .Text("Parâmetro");

                                    header.Cell()
                                        .Element(Cabecalho)
                                        .Text("Valor");

                                    header.Cell()
                                        .Element(Cabecalho)
                                        .Text("Interpretação");
                                });

                                Linha(
                                    table,
                                    "Textura",
                                    interpretacao.Textura ?? "",
                                    "");

                                Linha(
                                    table,
                                    "Potássio (K)",
                                    interpretacao.K.ToString("N2"),
                                    interpretacao.K_Interpretacao);

                                Linha(
                                    table,
                                    "CTC pH 7",
                                    interpretacao.CTCTpH7.ToString("N2"),
                                    interpretacao.CTCTpH7_Interpretacao);

                                Linha(
                                    table,
                                    "Ca + Mg",
                                    interpretacao.CaMg.ToString("N2"),
                                    interpretacao.CaMg_Interpretacao);

                                Linha(
                                    table,
                                    "Saturação por bases (V%)",
                                    $"{interpretacao.V:N2}%",
                                    interpretacao.V_Interpretacao);

                                Linha(
                                    table,
                                    "Saturação por Al (m%)",
                                    $"{interpretacao.M:N2}%",
                                    interpretacao.M_Interpretacao);

                                Linha(
                                    table,
                                    "Matéria orgânica",
                                    interpretacao.MO.ToString("N2"),
                                    interpretacao.MO_Interpretacao);

                                Linha(
                                    table,
                                    "pH",
                                    interpretacao.PH.ToString("N2"),
                                    interpretacao.PH_Interpretacao);

                                Linha(
                                    table,
                                    "P - Irrigado",
                                    interpretacao.P_Irrigado.ToString("N2"),
                                    interpretacao.P_Irrigado_Interpretacao);

                                Linha(
                                    table,
                                    "P - Sequeiro",
                                    interpretacao.P_Sequeiro.ToString("N2"),
                                    interpretacao.P_Sequeiro_Interpretacao);

                                Linha(
                                    table,
                                    "Enxofre (S)",
                                    interpretacao.S.ToString("N2"),
                                    interpretacao.S_Interpretacao);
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

                            if (correcaoSolo == null)
                            {
                                content.Item()
                                    .Border(1)
                                    .Padding(10)
                                    .Text(
                                        "Não foi encontrada uma recomendação de correção do solo para esta análise.");
                            }
                            else
                            {
                                content.Item()
                                    .Border(1)
                                    .Padding(10)
                                    .Column(col =>
                                    {
                                        col.Spacing(7);

                                        col.Item().Text(text =>
                                        {
                                            text.Span(
                                                "Saturação por bases desejada (V%): ").Bold();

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
                                                "Necessidade de calagem total: ").Bold();

                                            text.Span(
                                                $"{correcaoSolo.necessidade_calagem_total:N2} t");
                                        });

                                        col.Item().Text(text =>
                                        {
                                            text.Span(
                                                "Necessidade de gessagem total: ").Bold();

                                            text.Span(
                                                $"{correcaoSolo.necessidade_gessagem_total:N2} kg");
                                        });
                                    });
                            }

                            // =================================================
                            // FORMULAÇÕES POR FASE
                            // =================================================

                            content.Item()
                                .PaddingTop(5)
                                .Text("FORMULAÇÕES POR FASE")
                                .Bold()
                                .FontSize(14);

                            if (!fases.Any())
                            {
                                content.Item()
                                    .Text("Nenhuma fase de adubação foi informada.");
                            }

                            foreach (var fase in fases)
                            {
                                if (fase == null)
                                    continue;

                                content.Item()
                                    .Border(1)
                                    .Padding(9)
                                    .Column(col =>
                                    {
                                        col.Spacing(6);

                                        col.Item()
                                            .Text($"{fase.Tipo}: {fase.Nome}")
                                            .Bold()
                                            .FontSize(12);

                                        col.Item()
                                            .Text($"Status: {fase.Status}");

                                        col.Item()
                                            .Text(
                                                $"Mistura: {fase.QuantidadeKgHa:N2} kg/ha");

                                        col.Item()
                                            .Text(
                                                $"Quantidade para a área: " +
                                                $"{fase.QuantidadeKgArea:N2} kg");

                                        col.Item()
                                            .Text(
                                                $"N: {fase.NitrogenioKgHa:N2} kg/ha | " +
                                                $"P: {fase.FosforoKgHa:N2} kg/ha | " +
                                                $"K: {fase.PotassioKgHa:N2} kg/ha | " +
                                                $"S: {fase.EnxofreKgHa:N2} kg/ha");

                                        col.Item()
                                            .Text(
                                                $"Custo por hectare: " +
                                                $"R$ {fase.CustoPorHa:N2}");

                                        col.Item()
                                            .Text(
                                                $"Custo da fase na área: " +
                                                $"R$ {fase.CustoTotalArea:N2}");

                                        col.Item()
                                            .PaddingTop(4)
                                            .Text("Fertilizantes utilizados")
                                            .Bold();

                                        if (fase.Fertilizantes == null ||
                                            !fase.Fertilizantes.Any())
                                        {
                                            col.Item().Text(
                                                "Nenhum fertilizante informado para esta fase.");

                                            return;
                                        }

                                        col.Item().Table(table =>
                                        {
                                            table.ColumnsDefinition(columns =>
                                            {
                                                columns.RelativeColumn(2.2f);
                                                columns.RelativeColumn(1);
                                                columns.RelativeColumn(1);
                                                columns.RelativeColumn(1);
                                                columns.RelativeColumn(1.3f);
                                            });

                                            table.Header(header =>
                                            {
                                                header.Cell()
                                                    .Element(Cabecalho)
                                                    .Text("Fertilizante");

                                                header.Cell()
                                                    .Element(Cabecalho)
                                                    .AlignRight()
                                                    .Text("kg/ha");

                                                header.Cell()
                                                    .Element(Cabecalho)
                                                    .AlignRight()
                                                    .Text("kg na área");

                                                header.Cell()
                                                    .Element(Cabecalho)
                                                    .AlignRight()
                                                    .Text("g/planta");

                                                header.Cell()
                                                    .Element(Cabecalho)
                                                    .AlignRight()
                                                    .Text("Custo na área");
                                            });

                                            foreach (var fertilizante in fase.Fertilizantes)
                                            {
                                                if (fertilizante == null)
                                                    continue;

                                                table.Cell()
                                                    .Element(Celula)
                                                    .Text(fertilizante.Nome ?? "");

                                                table.Cell()
                                                    .Element(Celula)
                                                    .AlignRight()
                                                    .Text(
                                                        fertilizante.QuantidadeKgHa
                                                            .ToString("N2"));

                                                table.Cell()
                                                    .Element(Celula)
                                                    .AlignRight()
                                                    .Text(
                                                        fertilizante.QuantidadeKgArea
                                                            .ToString("N2"));

                                                table.Cell()
                                                    .Element(Celula)
                                                    .AlignRight()
                                                    .Text(
                                                        fertilizante.QuantidadeGramasPlanta
                                                            .ToString("N4"));

                                                table.Cell()
                                                    .Element(Celula)
                                                    .AlignRight()
                                                    .Text(
                                                        $"R$ {fertilizante.CustoTotalArea:N2}");
                                            }
                                        });
                                    });
                            }

                            // =================================================
                            // RESUMO GERAL DOS FERTILIZANTES
                            // =================================================

                            content.Item()
                                .PaddingTop(5)
                                .Text("RESUMO GERAL DOS FERTILIZANTES")
                                .Bold()
                                .FontSize(14);

                            if (!totalFertilizantes.Any())
                            {
                                content.Item().Text(
                                    "Não há fertilizantes em fases com status Ótimo.");
                            }
                            else
                            {
                                content.Item().Table(table =>
                                {
                                    table.ColumnsDefinition(columns =>
                                    {
                                        columns.RelativeColumn(2);
                                        columns.RelativeColumn(1.2f);
                                        columns.RelativeColumn(1);
                                    });

                                    table.Header(header =>
                                    {
                                        header.Cell()
                                            .Element(Cabecalho)
                                            .Text("Fertilizante");

                                        header.Cell()
                                            .Element(Cabecalho)
                                            .AlignRight()
                                            .Text("Quantidade total (kg)");

                                        header.Cell()
                                            .Element(Cabecalho)
                                            .AlignRight()
                                            .Text("Custo total");
                                    });

                                    foreach (var item in totalFertilizantes)
                                    {
                                        table.Cell()
                                            .Element(Celula)
                                            .Text(item.Nome);

                                        table.Cell()
                                            .Element(Celula)
                                            .AlignRight()
                                            .Text(
                                                item.Quantidade.ToString("N2"));

                                        table.Cell()
                                            .Element(Celula)
                                            .AlignRight()
                                            .Text(
                                                $"R$ {item.Custo:N2}");
                                    }
                                });
                            }

                            // =================================================
                            // CUSTO TOTAL
                            // =================================================

                            content.Item()
                                .PaddingTop(8)
                                .AlignRight()
                                .Text(
                                    $"CUSTO TOTAL DAS FASES ÓTIMAS: R$ {custoTotal:N2}")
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
                                "Agropasto • Adubação de Culturas Anuais • Página ");

                            text.CurrentPageNumber();
                        });
                });
            });

            return documento.GeneratePdf();
        }

        // =========================================================
        // LINHA DA TABELA
        // =========================================================

        private static void Linha(
            TableDescriptor table,
            string parametro,
            string valor,
            string? interpretacao)
        {
            table.Cell()
                .Element(Celula)
                .Text(parametro);

            table.Cell()
                .Element(Celula)
                .Text(valor);

            table.Cell()
                .Element(Celula)
                .Text(interpretacao ?? "");
        }

        // =========================================================
        // ESTILO DO CABEÇALHO
        // =========================================================

        private static IContainer Cabecalho(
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

        private static IContainer Celula(
            IContainer container)
        {
            return container
                .Border(1)
                .Padding(5);
        }
    }
}
