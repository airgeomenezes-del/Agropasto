
using System;
using System.Linq;
using Backend.Transferencias;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Backend.Services
{
    public class RelatorioSimplexGeralPdfService
    {
        public byte[] GerarPdf(RelatorioSimplexGeralPdfRequest dados)
        {
            if (dados == null)
                throw new ArgumentNullException(nameof(dados));

            var data = DateTime.Now;

            var formulacoes = dados.Formulacoes?
                .Where(f => f != null)
                .ToList() ?? new();

            // FORMULAÇÕES QUE POSSUEM RESULTADO
            var formulacoesCalculadas = formulacoes
                .Where(f => f.Resultado != null)
                .ToList();

            // AGRUPAMENTO GERAL DOS FERTILIZANTES UTILIZADOS
            var totalFertilizantes = formulacoesCalculadas
                .Where(f => f.Resultado?.Fertilizantes != null)
                .SelectMany(f => f.Resultado!.Fertilizantes)
                .Where(f => f != null)
                .GroupBy(f => f.Nome ?? "", StringComparer.OrdinalIgnoreCase)
                .Select(g => new
                {
                    Nome = g.Key,
                    Quantidade = g.Sum(x => x.Quantidade),
                    Custo = g.Sum(x => x.Custo)
                })
                .OrderBy(x => x.Nome)
                .ToList();

            // CUSTO GERAL DAS FORMULAÇÕES
            var custoTotal = formulacoesCalculadas
                .Sum(f => f.Resultado!.CustoTotal);

            var quantidadeTotal = formulacoesCalculadas
                .Sum(f => f.Resultado!.QuantidadeTotal);

            var documento = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(35);

                    page.DefaultTextStyle(x => x.FontSize(9));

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
                                    .Text("Formulação de Adubação")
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

                            content.Item()
                                .Text("FORMULAÇÕES DE ADUBAÇÃO")
                                .Bold()
                                .FontSize(14);

                            if (!formulacoes.Any())
                            {
                                content.Item()
                                    .Text("Nenhuma formulação foi informada.");

                                return;
                            }

                            // =================================================
                            // FORMULAÇÕES
                            // =================================================

                            foreach (var formulacao in formulacoes)
                            {
                                var exigencia = formulacao.Exigencia
                                    ?? new RelatorioSimplexGeralExigenciaDto();

                                var selecionados =
                                    formulacao.FertilizantesSelecionados?
                                        .Where(f => f != null)
                                        .ToList() ?? new();

                                var resultado = formulacao.Resultado;

                                var itensResultado = resultado?.Fertilizantes?
                                    .Where(f => f != null)
                                    .ToList() ?? new();

                                content.Item()
                                    .Border(1)
                                    .BorderColor(Colors.Grey.Lighten2)
                                    .Padding(10)
                                    .Column(col =>
                                    {
                                        col.Spacing(7);

                                        // IDENTIFICAÇÃO DA FORMULAÇÃO
                                        col.Item()
                                            .Text($"FORMULAÇÃO {formulacao.Numero}")
                                            .Bold()
                                            .FontSize(13)
                                            .FontColor(Colors.Green.Medium);

                                        // =================================================
                                        // EXIGÊNCIAS NUTRICIONAIS
                                        // =================================================

                                        col.Item()
                                            .Text("EXIGÊNCIAS NUTRICIONAIS")
                                            .Bold()
                                            .FontSize(11);

                                        col.Item().Table(table =>
                                        {
                                            table.ColumnsDefinition(columns =>
                                            {
                                                columns.RelativeColumn(1.3f);
                                                columns.RelativeColumn(1);
                                                columns.RelativeColumn(1);
                                            });

                                            table.Header(header =>
                                            {
                                                header.Cell()
                                                    .Element(Cabecalho)
                                                    .Text("Nutriente");

                                                header.Cell()
                                                    .Element(Cabecalho)
                                                    .AlignRight()
                                                    .Text("Mínimo (kg/ha)");

                                                header.Cell()
                                                    .Element(Cabecalho)
                                                    .AlignRight()
                                                    .Text("Máximo (kg/ha)");
                                            });

                                            LinhaExigencia(
                                                table, "Nitrogênio (N)",
                                                exigencia.NMin,
                                                exigencia.NMax);

                                            LinhaExigencia(
                                                table, "Fósforo (P)",
                                                exigencia.PMin,
                                                exigencia.PMax);

                                            LinhaExigencia(
                                                table, "Potássio (K)",
                                                exigencia.KMin,
                                                exigencia.KMax);

                                            LinhaExigencia(
                                                table, "Enxofre (S)",
                                                exigencia.SMin,
                                                exigencia.SMax);
                                        });

                                        col.Item().Text(
                                            $"Quantidade máxima da mistura: " +
                                            $"{formulacao.QuantidadeMaximaMistura:N2} kg/ha");

                                        // =================================================
                                        // FERTILIZANTES SELECIONADOS
                                        // =================================================

                                        col.Item()
                                            .PaddingTop(4)
                                            .Text("FERTILIZANTES SELECIONADOS E LIMITES")
                                            .Bold()
                                            .FontSize(11);

                                        if (!selecionados.Any())
                                        {
                                            col.Item().Text(
                                                "Nenhum fertilizante foi selecionado.");
                                        }
                                        else
                                        {
                                            col.Item().Table(table =>
                                            {
                                                table.ColumnsDefinition(columns =>
                                                {
                                                    columns.RelativeColumn(2.1f);
                                                    columns.RelativeColumn(0.8f);
                                                    columns.RelativeColumn(0.8f);
                                                    columns.RelativeColumn(0.8f);
                                                    columns.RelativeColumn(0.8f);
                                                    columns.RelativeColumn(0.9f);
                                                    columns.RelativeColumn(0.9f);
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
                                                        .Text("N %");

                                                    header.Cell()
                                                        .Element(Cabecalho)
                                                        .AlignRight()
                                                        .Text("P₂O₅ %");

                                                    header.Cell()
                                                        .Element(Cabecalho)
                                                        .AlignRight()
                                                        .Text("K₂O %");

                                                    header.Cell()
                                                        .Element(Cabecalho)
                                                        .AlignRight()
                                                        .Text("S %");

                                                    header.Cell()
                                                        .Element(Cabecalho)
                                                        .AlignRight()
                                                        .Text("Mín. kg");

                                                    header.Cell()
                                                        .Element(Cabecalho)
                                                        .AlignRight()
                                                        .Text("Máx. kg");

                                                    header.Cell()
                                                        .Element(Cabecalho)
                                                        .AlignRight()
                                                        .Text("R$/kg");
                                                });

                                                foreach (var fertilizante in selecionados)
                                                {
                                                    table.Cell()
                                                        .Element(Celula)
                                                        .Text(fertilizante.Nome ?? "");

                                                    // Multiplica por 100 somente para exibição.
                                                    table.Cell()
                                                        .Element(Celula)
                                                        .AlignRight()
                                                        .Text((fertilizante.N * 100).ToString("N2"));

                                                    table.Cell()
                                                        .Element(Celula)
                                                        .AlignRight()
                                                        .Text((fertilizante.P * 100).ToString("N2"));

                                                    table.Cell()
                                                        .Element(Celula)
                                                        .AlignRight()
                                                        .Text((fertilizante.K * 100).ToString("N2"));

                                                    table.Cell()
                                                        .Element(Celula)
                                                        .AlignRight()
                                                        .Text((fertilizante.S * 100).ToString("N2"));

                                                    table.Cell()
                                                        .Element(Celula)
                                                        .AlignRight()
                                                        .Text(fertilizante.QuantidadeMinima.ToString("N2"));

                                                    table.Cell()
                                                        .Element(Celula)
                                                        .AlignRight()
                                                        .Text(fertilizante.QuantidadeMaxima.ToString("N2"));

                                                    table.Cell()
                                                        .Element(Celula)
                                                        .AlignRight()
                                                        .Text($"R$ {fertilizante.Preco:N2}");
                                                }
                                            });
                                        }

                                        // =================================================
                                        // RESULTADO DA FORMULAÇÃO
                                        // =================================================

                                        col.Item()
                                            .PaddingTop(5)
                                            .Text("RESULTADO DA FORMULAÇÃO")
                                            .Bold()
                                            .FontSize(11);

                                        if (resultado == null)
                                        {
                                            col.Item()
                                                .Text("Esta formulação ainda não possui resultado calculado.");
                                        }
                                        else
                                        {
                                            col.Item()
                                                .Border(1)
                                                .BorderColor(Colors.Grey.Lighten2)
                                                .Padding(8)
                                                .Column(res =>
                                                {
                                                    res.Spacing(5);

                                                    res.Item().Text(text =>
                                                    {
                                                        text.Span("Status: ").Bold();
                                                        text.Span(resultado.Status ?? "");
                                                    });

                                                    res.Item().Text(text =>
                                                    {
                                                        text.Span("Custo total: ").Bold();
                                                        text.Span($"R$ {resultado.CustoTotal:N2}");
                                                    });

                                                    res.Item().Text(text =>
                                                    {
                                                        text.Span("Quantidade total: ").Bold();
                                                        text.Span($"{resultado.QuantidadeTotal:N2} kg");
                                                    });

                                                    res.Item().Text(
                                                        $"N: {resultado.TotalN:N2} kg | " +
                                                        $"P: {resultado.TotalP:N2} kg | " +
                                                        $"K: {resultado.TotalK:N2} kg | " +
                                                        $"S: {resultado.TotalS:N2} kg");
                                                });

                                            // COMPOSIÇÃO DA MISTURA
                                            col.Item()
                                                .PaddingTop(3)
                                                .Text("FERTILIZANTES UTILIZADOS")
                                                .Bold();

                                            if (!itensResultado.Any())
                                            {
                                                col.Item().Text(
                                                    "Nenhum fertilizante foi utilizado.");
                                            }
                                            else
                                            {
                                                col.Item().Table(table =>
                                                {
                                                    table.ColumnsDefinition(columns =>
                                                    {
                                                        columns.RelativeColumn(2.2f);
                                                        columns.RelativeColumn(1.1f);
                                                        columns.RelativeColumn(1.1f);
                                                        columns.RelativeColumn(1.2f);
                                                    });

                                                    table.Header(header =>
                                                    {
                                                        header.Cell()
                                                            .Element(Cabecalho)
                                                            .Text("Fertilizante");

                                                        header.Cell()
                                                            .Element(Cabecalho)
                                                            .AlignRight()
                                                            .Text("Quantidade (kg)");

                                                        header.Cell()
                                                            .Element(Cabecalho)
                                                            .AlignRight()
                                                            .Text("Preço (R$/kg)");

                                                        header.Cell()
                                                            .Element(Cabecalho)
                                                            .AlignRight()
                                                            .Text("Custo (R$)");
                                                    });

                                                    foreach (var item in itensResultado)
                                                    {
                                                        table.Cell()
                                                            .Element(Celula)
                                                            .Text(item.Nome ?? "");

                                                        table.Cell()
                                                            .Element(Celula)
                                                            .AlignRight()
                                                            .Text(item.Quantidade.ToString("N2"));

                                                        table.Cell()
                                                            .Element(Celula)
                                                            .AlignRight()
                                                            .Text($"R$ {item.Preco:N2}");

                                                        table.Cell()
                                                            .Element(Celula)
                                                            .AlignRight()
                                                            .Text($"R$ {item.Custo:N2}");
                                                    }
                                                });
                                            }
                                        }
                                    });
                            }

                            // =================================================
                            // RESUMO GERAL
                            // =================================================

                            content.Item()
                                .PaddingTop(5)
                                .Text("RESUMO GERAL DOS FERTILIZANTES")
                                .Bold()
                                .FontSize(14);

                            if (!totalFertilizantes.Any())
                            {
                                content.Item().Text(
                                    "Não há fertilizantes em formulações calculadas.");
                            }
                            else
                            {
                                content.Item().Table(table =>
                                {
                                    table.ColumnsDefinition(columns =>
                                    {
                                        columns.RelativeColumn(2);
                                        columns.RelativeColumn(1.2f);
                                        columns.RelativeColumn(1.2f);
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
                                            .Text("Custo total (R$)");
                                    });

                                    foreach (var item in totalFertilizantes)
                                    {
                                        table.Cell()
                                            .Element(Celula)
                                            .Text(item.Nome);

                                        table.Cell()
                                            .Element(Celula)
                                            .AlignRight()
                                            .Text(item.Quantidade.ToString("N2"));

                                        table.Cell()
                                            .Element(Celula)
                                            .AlignRight()
                                            .Text($"R$ {item.Custo:N2}");
                                    }
                                });
                            }

                            // =================================================
                            // INDICADORES GERAIS
                            // =================================================

                            content.Item()
                                .Border(1)
                                .BorderColor(Colors.Grey.Lighten2)
                                .Padding(10)
                                .Column(resumo =>
                                {
                                    resumo.Spacing(5);

                                    resumo.Item()
                                        .Text("RESUMO DAS FORMULAÇÕES")
                                        .Bold()
                                        .FontSize(11);

                                    resumo.Item().Text(
                                        $"Total de formulações: {formulacoes.Count}");

                                    resumo.Item().Text(
                                        $"Formulações calculadas: {formulacoesCalculadas.Count}");

                                    resumo.Item().Text(
                                        $"Quantidade total das misturas: {quantidadeTotal:N2} kg");

                                    resumo.Item()
                                        .PaddingTop(4)
                                        .AlignRight()
                                        .Text($"CUSTO TOTAL: R$ {custoTotal:N2}")
                                        .Bold()
                                        .FontSize(13)
                                        .FontColor(Colors.Green.Medium);
                                });
                        });

                    // =================================================
                    // RODAPÉ
                    // =================================================

                    page.Footer()
                        .AlignCenter()
                        .Text(text =>
                        {
                            text.Span(
                                "Agropasto • Formulação de Adubação • Página ");

                            text.CurrentPageNumber();
                        });
                });
            });

            return documento.GeneratePdf();
        }

        // =====================================================
        // LINHA DAS EXIGÊNCIAS
        // =====================================================

        private static void LinhaExigencia(
            TableDescriptor table,
            string nutriente,
            double minimo,
            double maximo)
        {
            table.Cell()
                .Element(Celula)
                .Text(nutriente);

            table.Cell()
                .Element(Celula)
                .AlignRight()
                .Text(minimo.ToString("N2"));

            table.Cell()
                .Element(Celula)
                .AlignRight()
                .Text(maximo.ToString("N2"));
        }

        // =====================================================
        // ESTILO DO CABEÇALHO DAS TABELAS
        // =====================================================

        private static IContainer Cabecalho(IContainer container)
        {
            return container
                .Background(Colors.Green.Medium)
                .Border(1)
                .Padding(5)
                .DefaultTextStyle(x =>
                    x.Bold()
                     .FontColor(Colors.White));
        }

        // =====================================================
        // ESTILO DAS CÉLULAS
        // =====================================================

        private static IContainer Celula(IContainer container)
        {
            return container
                .Border(1)
                .Padding(5);
        }
    }
}
