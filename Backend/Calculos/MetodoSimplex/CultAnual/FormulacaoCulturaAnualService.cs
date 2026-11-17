
using System;
using System.Linq;
using Agropasto.Caches;
using Backend.Milho;

namespace Backend.Services
{
    public class FormulacaoCulturaAnualService
    {
        private readonly FormulacaoService _formulacaoService;

        public FormulacaoCulturaAnualService(
            FormulacaoService formulacaoService)
        {
            _formulacaoService = formulacaoService;
        }

        public FormulacaoMilhoFaseResultado CalcularFase(
            SimplexEntrada entrada,
            double areaHa,
            int culturaAnualId,
            double populacaoPadraoHa = 0,
            double populacaoAtualHa = 0)
        {
            if (entrada == null)
                throw new ArgumentException(
                    "Informe os dados da formulação.");

            if (areaHa <= 0)
                throw new ArgumentException(
                    "A área deve ser maior que zero.");

            if (entrada.Exigencia == null)
                throw new ArgumentException(
                    "Informe as exigências da fase.");

            if (entrada.Fertilizantes == null ||
                entrada.Fertilizantes.Count == 0)
                throw new ArgumentException(
                    "Selecione os fertilizantes da fase.");

            // ID 4 = Melancia.
            // ID 7 = Mandioca.
            // Ambas utilizam ajuste pela população de plantas.
            bool aplicarFatorPopulacao =
                culturaAnualId == 4 ||
                culturaAnualId == 7;

            double fatorPopulacao = 1.0;

            if (aplicarFatorPopulacao)
            {
                if (populacaoPadraoHa <= 0 ||
                    populacaoAtualHa <= 0)
                {
                    throw new ArgumentException(
                        "Para esta cultura, informe populações padrão " +
                        "e atual maiores que zero.");
                }

                fatorPopulacao =
                    populacaoAtualHa / populacaoPadraoHa;
            }

            // Para todas as demais culturas, o fator permanece 1.
            // As exigências originais são preservadas.
            var entradaAjustada = new SimplexEntrada
            {
                QuantidadeMaximaMistura =
                    entrada.QuantidadeMaximaMistura *
                    fatorPopulacao,

                Exigencia = new ExigenciaEntrada
                {
                    NMin = entrada.Exigencia.NMin * fatorPopulacao,
                    NMax = entrada.Exigencia.NMax * fatorPopulacao,

                    PMin = entrada.Exigencia.PMin * fatorPopulacao,
                    PMax = entrada.Exigencia.PMax * fatorPopulacao,

                    KMin = entrada.Exigencia.KMin * fatorPopulacao,
                    KMax = entrada.Exigencia.KMax * fatorPopulacao,

                    SMin = entrada.Exigencia.SMin * fatorPopulacao,
                    SMax = entrada.Exigencia.SMax * fatorPopulacao
                },

                Fertilizantes = entrada.Fertilizantes
                    .Select(f => new FertilizanteEntrada
                    {
                        Nome = f.Nome,
                        Preco = f.Preco,
                        N = f.N,
                        P = f.P,
                        K = f.K,
                        S = f.S,

                        QuantidadeMinima =
                            f.QuantidadeMinima * fatorPopulacao,

                        QuantidadeMaxima =
                            f.QuantidadeMaxima * fatorPopulacao
                    })
                    .ToList()
            };

            // Uma chamada corresponde a uma única fase.
            var formulacao =
                _formulacaoService.Calcular(entradaAjustada);

            var resultado = new FormulacaoMilhoFaseResultado
            {
                Status = formulacao.Status,
                AreaHa = areaHa,
                PopulacaoPadraoHa = populacaoPadraoHa,
                PopulacaoAtualHa = populacaoAtualHa
            };

            if (formulacao.Status != "Ótimo")
                return resultado;

            resultado.QuantidadeTotalKgHa =
                formulacao.QuantidadeTotal;

            resultado.QuantidadeTotalAreaKg =
                formulacao.QuantidadeTotal * areaHa;

            resultado.TotalNKgHa = formulacao.TotalN;
            resultado.TotalPKgHa = formulacao.TotalP;
            resultado.TotalKKgHa = formulacao.TotalK;
            resultado.TotalSKgHa = formulacao.TotalS;

            resultado.TotalNKgArea = formulacao.TotalN * areaHa;
            resultado.TotalPKgArea = formulacao.TotalP * areaHa;
            resultado.TotalKKgArea = formulacao.TotalK * areaHa;
            resultado.TotalSKgArea = formulacao.TotalS * areaHa;

            resultado.CustoPorHa = formulacao.CustoTotal;
            resultado.CustoTotalArea =
                formulacao.CustoTotal * areaHa;

            foreach (var item in formulacao.Fertilizantes)
            {
                var cadastro = entradaAjustada.Fertilizantes
                    .FirstOrDefault(f =>
                        string.Equals(
                            f.Nome,
                            item.Nome,
                            StringComparison.OrdinalIgnoreCase));

                if (cadastro == null)
                    continue;

                double quantidadeKgHa = item.Quantidade;

                resultado.Fertilizantes.Add(
                    new FertilizanteMilhoFaseResultado
                    {
                        Nome = item.Nome,

                        QuantidadeKgHa = quantidadeKgHa,

                        QuantidadeKgArea =
                            quantidadeKgHa * areaHa,

                        // Indicador por planta, quando houver
                        // população informada. Não altera o Simplex.
                        QuantidadeGramasPlantaPadrao =
                            populacaoAtualHa > 0
                                ? quantidadeKgHa * 1000 /
                                  populacaoAtualHa
                                : 0,

                        NKgHa = quantidadeKgHa * cadastro.N,
                        PKgHa = quantidadeKgHa * cadastro.P,
                        KKgHa = quantidadeKgHa * cadastro.K,
                        SKgHa = quantidadeKgHa * cadastro.S,

                        CustoPorHa =
                            quantidadeKgHa * cadastro.Preco,

                        CustoTotalArea =
                            quantidadeKgHa *
                            cadastro.Preco *
                            areaHa
                    });
            }

            return resultado;
        }
    }
}
