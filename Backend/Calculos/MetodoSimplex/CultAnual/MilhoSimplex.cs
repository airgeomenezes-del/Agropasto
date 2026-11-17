using Agropasto.Caches;

using Backend.Services;

namespace Backend.Milho
{
    public class FormulacaoMilhoService
    {
        private readonly FormulacaoService _formulacaoService;

        public FormulacaoMilhoService(
            FormulacaoService formulacaoService)
        {
            _formulacaoService = formulacaoService;
        }

        public FormulacaoMilhoFaseResultado CalcularFase(
            SimplexEntrada entrada,
            double areaHa,
            double populacaoPadraoHa,
            double populacaoAtualHa)
        {
            if (entrada == null)
                throw new ArgumentException(
                    "Informe os dados da formulação.");

            if (areaHa <= 0)
                throw new ArgumentException(
                    "A área da análise deve ser maior que zero.");

            if (populacaoPadraoHa <= 0 ||
                populacaoAtualHa <= 0)
                throw new ArgumentException(
                    "As populações devem ser maiores que zero.");

            if (entrada.Exigencia == null)
                throw new ArgumentException(
                    "Informe as exigências da fase.");

            if (entrada.Fertilizantes == null ||
                entrada.Fertilizantes.Count == 0)
                throw new ArgumentException(
                    "Selecione os fertilizantes da fase.");

            // A recomendação por planta é calculada pela
            // população padrão. A população atual altera
            // proporcionalmente a necessidade por hectare.
            double fatorPopulacao =
                populacaoAtualHa / populacaoPadraoHa;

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
            resultado.CustoTotalArea = formulacao.CustoTotal * areaHa;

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

                        QuantidadeGramasPlantaPadrao =
                            quantidadeKgHa * 1000 /
                            populacaoAtualHa,

                        NKgHa = quantidadeKgHa * cadastro.N,
                        PKgHa = quantidadeKgHa * cadastro.P,
                        KKgHa = quantidadeKgHa * cadastro.K,
                        SKgHa = quantidadeKgHa * cadastro.S,

                        CustoPorHa =
                            quantidadeKgHa * cadastro.Preco,

                        CustoTotalArea =
                            quantidadeKgHa * cadastro.Preco * areaHa
                    });
            }

            return resultado;
        }
    }

    public class FormulacaoMilhoFaseResultado
    {
        public string Status { get; set; } = "";

        public double AreaHa { get; set; }

        public double PopulacaoPadraoHa { get; set; }

        public double PopulacaoAtualHa { get; set; }

        public double QuantidadeTotalKgHa { get; set; }

        public double QuantidadeTotalAreaKg { get; set; }

        public double TotalNKgHa { get; set; }
        public double TotalPKgHa { get; set; }
        public double TotalKKgHa { get; set; }
        public double TotalSKgHa { get; set; }

        public double TotalNKgArea { get; set; }
        public double TotalPKgArea { get; set; }
        public double TotalKKgArea { get; set; }
        public double TotalSKgArea { get; set; }

        public double CustoPorHa { get; set; }

        public double CustoTotalArea { get; set; }

        public List<FertilizanteMilhoFaseResultado> Fertilizantes
        {
            get;
            set;
        } = new();
    }

    public class FertilizanteMilhoFaseResultado
    {
        public string Nome { get; set; } = "";

        public double QuantidadeKgHa { get; set; }

        public double QuantidadeKgArea { get; set; }

        public double QuantidadeGramasPlantaPadrao { get; set; }

        public double NKgHa { get; set; }
        public double PKgHa { get; set; }
        public double KKgHa { get; set; }
        public double SKgHa { get; set; }

        public double CustoPorHa { get; set; }

        public double CustoTotalArea { get; set; }
    }
}
