
using Agropasto.Caches;
using Backend.Milho;
using Backend.Transferencias;
using Backend.ClassesDadosTemporarios.CulturaAnual;
using Backend.Feijao;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Backend.Services
{
    public class AdubacaoAnualRequest
    {
        public int AnaliseId { get; set; }
        public int CulturaAnualId { get; set; }
        public double ProdutividadeTonHa { get; set; }
        public bool PlantioDireto { get; set; }
        public bool Irrigado { get; set; }
        public string PotencialRespostaN { get; set; } = "Normal";
        public bool GessagemRealizada { get; set; }
    }

    public class AdubacaoAnualResultado
    {
        public int AnaliseId { get; set; }
        public int CulturaAnualId { get; set; }
        public string Cultura { get; set; } = "";
        public double ProdutividadeTonHa { get; set; }
        public double AreaHa { get; set; }
        public double ArgilaPercentual { get; set; }
        public double PotassioInterpretado { get; set; }

        public string InterpretacaoPotassio { get; set; } = "";
        public string InterpretacaoFosforo { get; set; } = "";
        public bool PotassioAdequado { get; set; }

        public double NitrogenioFundacao { get; set; }
        public double FosforoFundacao { get; set; }
        public double PotassioFundacao { get; set; }

        public double NitrogenioCobertura { get; set; }
        public double PotassioCobertura { get; set; }

        public AdubacaoFeijaoResultado? RecomendacaoFeijao { get; set; }

        // Retorno específico das três fases da melancia.
        public ResultadoAdubacaoMelancia? RecomendacaoMelancia { get; set; }

        public List<AplicacaoNitrogenioMilho> Aplicacoes { get; set; }
            = new();
    }

    public class AdubacaoAnualService
    {
        private readonly FormulacaoMilhoService _formulacaoMilhoService;
        private readonly FormulacaoFeijaoService _formulacaoFeijaoService;
        private readonly FormulacaoCulturaAnualService _formulacaoCulturaAnualService;

        private readonly SupabaseService _supabase;
        private readonly CulturasAnuaisService _culturas;
        private readonly FeijaoS _feijao;

        private readonly AdubacaoMilhoFundacao _fundacao = new();
        private readonly AdubacaoMilhoCobertura _cobertura = new();
        private readonly ParcelamentoNitrogenioMilho _parcelamento = new();

        private readonly AdubacaoArrozFundacao _arrozFundacao = new();
        private readonly AdubacaoArrozCobertura _arrozCobertura = new();

        private readonly AdubacaoAlgodaoFundacao _algodaoFundacao = new();
        private readonly AdubacaoAlgodaoCobertura _algodaoCobertura = new();

        private readonly AdubacaoSojaFundacao _sojaFundacao = new();

        private readonly AdubacaoLeguminosasAdubosVerdesFundacao
            _leguminosasFundacao = new();

        private readonly AdubacaoMandiocaFundacao _mandiocaFundacao = new();
        private readonly AdubacaoMandiocaCobertura _mandiocaCobertura = new();

        private readonly AdubacaoMilhetoFundacao _milhetoFundacao = new();
        private readonly AdubacaoMilhetoCobertura _milhetoCobertura = new();

        private readonly AdubacaoSorgoFundacao _sorgoFundacao = new();
        private readonly AdubacaoSorgoCobertura _sorgoCobertura = new();

        private readonly AdubacaoMelanciaFundacao _melanciaFundacao;

        public AdubacaoAnualService(
            SupabaseService supabase,
            CulturasAnuaisService culturas,
            FormulacaoMilhoService formulacaoMilhoService,
            FormulacaoFeijaoService formulacaoFeijaoService,
            FormulacaoCulturaAnualService formulacaoCulturaAnualService,
            FeijaoS feijao,
            AdubacaoMelanciaFundacao melancia)
        {
            _supabase = supabase;
            _culturas = culturas;
            _formulacaoMilhoService = formulacaoMilhoService;
            _formulacaoFeijaoService = formulacaoFeijaoService;
            _formulacaoCulturaAnualService = formulacaoCulturaAnualService;
            _feijao = feijao;
            _melanciaFundacao = melancia;
        }

        public async Task<AdubacaoAnualResultado> Calcular(
            AdubacaoAnualRequest request,
            string usuarioId)
        {
            if (request == null)
                throw new ArgumentException(
                    "Informe os dados da adubação.");

            if (request.AnaliseId <= 0)
                throw new ArgumentException(
                    "Selecione uma análise válida.");

            if (request.CulturaAnualId <= 0)
                throw new ArgumentException(
                    "Selecione uma cultura anual.");

            if (string.IsNullOrWhiteSpace(usuarioId))
                throw new ArgumentException(
                    "Não foi possível identificar o usuário.");

            var cultura = _culturas.ObterPorId(request.CulturaAnualId);

            if (cultura == null)
                throw new ArgumentException(
                    "Cultura anual não encontrada.");

            int id = cultura.Id;
            double produtividade = request.ProdutividadeTonHa;

            // A melancia não utiliza produtividade como parâmetro.
            if (id == 4)
                produtividade = 0;
            else
                ValidarProdutividade(id, produtividade);

            var analise = await _supabase.BuscarAnalise(
                request.AnaliseId,
                usuarioId);

            if (analise == null)
                throw new ArgumentException(
                    "Análise não encontrada ou não pertence ao usuário.");

            double areaHa = Convert.ToDouble(analise.area);

            if (areaHa <= 0)
                throw new ArgumentException(
                    "A área cadastrada deve ser maior que zero.");

            var interpretacao = await _supabase.InterpretarAnalise(
                request.AnaliseId,
                usuarioId);

            if (interpretacao == null)
                throw new ArgumentException(
                    "Não foi possível obter a interpretação do solo.");

            double argila = Convert.ToDouble(analise.Argila);

            if (argila > 100 && argila <= 1000)
                argila /= 10.0;

            if (argila < 0 || argila > 100)
                throw new ArgumentException(
                    "Teor de argila inválido na análise de solo.");

            string interpretacaoK =
                interpretacao.K_Interpretacao?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(interpretacaoK))
                throw new ArgumentException(
                    "A interpretação do potássio não está preenchida.");

            bool potassioAdequado = interpretacaoK.Equals(
                "Adequado",
                StringComparison.OrdinalIgnoreCase);

            string interpretacaoP = request.Irrigado
                ? interpretacao.P_Irrigado_Interpretacao?.Trim() ?? ""
                : interpretacao.P_Sequeiro_Interpretacao?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(interpretacaoP))
                throw new ArgumentException(
                    "A interpretação do fósforo para o sistema selecionado não está preenchida.");

            // =====================================================
            // FEIJÃO
            // =====================================================
            if (id == 2)
            {
                var requestFeijao = new AdubacaoFeijaoRequest
                {
                    ExpectativaProducao = produtividade,
                    PotencialRespostaN = request.PotencialRespostaN,
                    GessagemRealizada = request.GessagemRealizada
                };

                var recFeijao = _feijao.ChamarAdubacaoFeijao(
                    requestFeijao,
                    analise,
                    interpretacaoP,
                    interpretacaoK);

                return CriarResultado(
                    request,
                    cultura.Nome,
                    areaHa,
                    argila,
                    interpretacao.K,
                    interpretacaoK,
                    interpretacaoP,
                    potassioAdequado,
                    recFeijao.NSemeadura,
                    recFeijao.PSemeadura,
                    recFeijao.KSemeadura,
                    recFeijao.NCobertura,
                    recFeijao.KCobertura,
                    recomendacaoFeijao: recFeijao);
            }

            // =====================================================
            // MILHO
            // =====================================================
            if (id == 1)
            {
                string exigenciaMilho =
                    ExigenciaAltoOuBaixo(interpretacaoP);

                double nFundacao = _fundacao.NMilho(produtividade);

                double pFundacao = _fundacao.PMilho(
                    exigenciaMilho,
                    produtividade);

                double kFundacao = _fundacao.KMilho(
                    exigenciaMilho,
                    produtividade);

                double nCobertura = _cobertura.NMilho(produtividade);

                double kCobertura = _cobertura.KMilho(produtividade);

                var aplicacoes = _parcelamento.Calcular(
                    argila,
                    nCobertura,
                    kCobertura,
                    potassioAdequado,
                    request.PlantioDireto,
                    request.Irrigado);

                return CriarResultado(
                    request,
                    cultura.Nome,
                    areaHa,
                    argila,
                    interpretacao.K,
                    interpretacaoK,
                    interpretacaoP,
                    potassioAdequado,
                    nFundacao,
                    pFundacao,
                    kFundacao,
                    nCobertura,
                    potassioAdequado ? kCobertura : 0,
                    aplicacoes: aplicacoes);
            }

            string exigencia = ExigenciaAltoOuBaixo(interpretacaoP);

            double nFundacaoAnual = 0;
            double pFundacaoAnual = 0;
            double kFundacaoAnual = 0;
            double nCoberturaAnual = 0;
            double kCoberturaAnual = 0;

            var aplicacoesAnuais =
                new List<AplicacaoNitrogenioMilho>();

            switch (id)
            {
                // =================================================
                // ARROZ
                // =================================================
                case 3:
                    nFundacaoAnual = _arrozFundacao.NArroz(
                        exigencia,
                        produtividade);

                    pFundacaoAnual = _arrozFundacao.FArroz(
                        exigencia,
                        produtividade);

                    kFundacaoAnual = _arrozFundacao.KArroz(
                        exigencia,
                        produtividade);

                    nCoberturaAnual =
                        _arrozCobertura.NCcoberturaArroz(
                            produtividade);

                    if (nCoberturaAnual > 0)
                    {
                        aplicacoesAnuais.Add(CriarAplicacao(
                            "Cobertura",
                            nCoberturaAnual,
                            0));
                    }
                    break;

                // =================================================
                // MELANCIA
                // =================================================
                case 4:
                    {
                        double fosforoSolo = Convert.ToDouble(analise.PMehlich);
                        double potassioSolo = Convert.ToDouble(analise.K);

                        var recomendacaoMelancia = _melanciaFundacao.Calcular(
                            fosforoSolo,
                            potassioSolo,
                            exigencia,
                            produtividade);


                        double nCoberturas =
                            recomendacaoMelancia.PrimeiraCobertura.N +
                            recomendacaoMelancia.SegundaCobertura.N;

                        double kCoberturas =
                            recomendacaoMelancia.PrimeiraCobertura.K2O +
                            recomendacaoMelancia.SegundaCobertura.K2O;

                        return CriarResultado(
                            request,
                            cultura.Nome,
                            areaHa,
                            argila,
                            interpretacao.K,
                            interpretacaoK,
                            interpretacaoP,
                            potassioAdequado,
                            recomendacaoMelancia.Fundacao.N,
                            recomendacaoMelancia.Fundacao.P2O5,
                            recomendacaoMelancia.Fundacao.K2O,
                            Math.Round(nCoberturas, 2, MidpointRounding.AwayFromZero),
                            Math.Round(kCoberturas, 2, MidpointRounding.AwayFromZero),
                            recomendacaoMelancia: recomendacaoMelancia);
                    }

                // =================================================
                // SOJA
                // =================================================
                case 5:
                    pFundacaoAnual = _sojaFundacao.Fsoja(
                        exigencia,
                        produtividade);

                    kFundacaoAnual = _sojaFundacao.Ksoja(
                        exigencia,
                        produtividade);

                    if (_sojaFundacao.DeveParcelarPotassioSoja(
                        exigencia,
                        produtividade))
                    {
                        double kSemeadura =
                            _sojaFundacao.KSojaSemeadura(
                                exigencia,
                                produtividade);

                        double kCobertura =
                            _sojaFundacao.KSojaCobertura(
                                exigencia,
                                produtividade);

                        kFundacaoAnual = kSemeadura;
                        kCoberturaAnual = kCobertura;

                        if (kCoberturaAnual > 0)
                        {
                            aplicacoesAnuais.Add(CriarAplicacao(
                                "Cobertura de potássio",
                                0,
                                kCoberturaAnual));
                        }
                    }
                    break;

                // =================================================
                // LEGUMINOSAS E ADUBOS VERDES
                // =================================================
                case 6:
                    pFundacaoAnual =
                        _leguminosasFundacao
                            .FLeguminosasAdubosVerdes(
                                interpretacaoP);

                    kFundacaoAnual =
                        _leguminosasFundacao
                            .KLeguminosasAdubosVerdes(
                                interpretacaoK);
                    break;

                // =================================================
                // MANDIOCA
                // =================================================
                case 7:
                    pFundacaoAnual = _mandiocaFundacao.FMandioca(
                        exigencia,
                        produtividade);

                    kFundacaoAnual = _mandiocaFundacao.KMandioca(
                        exigencia,
                        produtividade);

                    double nMandiocaPrimeira =
                        _mandiocaCobertura.NPrimeiraCobertura(
                            produtividade,
                            argila);

                    double nMandiocaSegunda =
                        _mandiocaCobertura.NSegundaCobertura(
                            produtividade,
                            argila);

                    double kMandiocaPrimeira =
                        _mandiocaCobertura.KPrimeiraCobertura(
                            exigencia,
                            produtividade,
                            argila);

                    double kMandiocaSegunda =
                        _mandiocaCobertura.KSegundaCobertura(
                            exigencia,
                            produtividade,
                            argila);

                    if (nMandiocaPrimeira > 0 ||
                        kMandiocaPrimeira > 0)
                    {
                        aplicacoesAnuais.Add(CriarAplicacao(
                            "Primeira cobertura",
                            nMandiocaPrimeira,
                            kMandiocaPrimeira));
                    }

                    if (nMandiocaSegunda > 0 ||
                        kMandiocaSegunda > 0)
                    {
                        aplicacoesAnuais.Add(CriarAplicacao(
                            "Segunda cobertura",
                            nMandiocaSegunda,
                            kMandiocaSegunda));
                    }

                    nCoberturaAnual =
                        nMandiocaPrimeira + nMandiocaSegunda;

                    kCoberturaAnual =
                        kMandiocaPrimeira + kMandiocaSegunda;
                    break;

                // =================================================
                // MILHETO
                // =================================================
                case 8:
                    nFundacaoAnual = _milhetoFundacao.Nmilheto();

                    pFundacaoAnual = _milhetoFundacao.Fmilheto(
                        exigencia,
                        produtividade);

                    kFundacaoAnual = _milhetoFundacao.Kmilheto(
                        exigencia,
                        produtividade);

                    double nMilhetoPrimeira =
                        _milhetoCobertura.NPrimeiraCoberturaMilheto(
                            produtividade,
                            argila);

                    double nMilhetoSegunda =
                        _milhetoCobertura.NSegundaCoberturaMilheto(
                            produtividade,
                            argila);

                    if (nMilhetoPrimeira > 0)
                    {
                        aplicacoesAnuais.Add(CriarAplicacao(
                            "Primeira cobertura",
                            nMilhetoPrimeira,
                            0));
                    }

                    if (nMilhetoSegunda > 0)
                    {
                        aplicacoesAnuais.Add(CriarAplicacao(
                            "Segunda cobertura",
                            nMilhetoSegunda,
                            0));
                    }

                    nCoberturaAnual =
                        nMilhetoPrimeira + nMilhetoSegunda;
                    break;

                // =================================================
                // ALGODÃO
                // =================================================
                case 9:
                    nFundacaoAnual = _algodaoFundacao.NAlgodao(
                        exigencia,
                        produtividade);

                    pFundacaoAnual = _algodaoFundacao.FAlgodao(
                        exigencia,
                        produtividade);

                    double kAlgodaoTotal =
                        _algodaoFundacao.KAlgodao(
                            exigencia,
                            produtividade);

                    nCoberturaAnual =
                        _algodaoCobertura.NCcoberturaAlgodao(
                            produtividade);

                    double nAlgodaoPrimeira =
                        _algodaoCobertura.NAlgodaoPrimeiraCobertura(
                            nCoberturaAnual);

                    double nAlgodaoSegunda =
                        _algodaoCobertura.NAlgodaoSegundaCobertura(
                            nCoberturaAnual);

                    if (nAlgodaoPrimeira > 0)
                    {
                        aplicacoesAnuais.Add(CriarAplicacao(
                            "Primeira cobertura",
                            nAlgodaoPrimeira,
                            0));
                    }

                    if (nAlgodaoSegunda > 0)
                    {
                        aplicacoesAnuais.Add(CriarAplicacao(
                            "Segunda cobertura",
                            nAlgodaoSegunda,
                            0));
                    }

                    nCoberturaAnual =
                        nAlgodaoPrimeira + nAlgodaoSegunda;

                    if (_algodaoFundacao.DeveParcelarPotassio(
                        exigencia,
                        produtividade))
                    {
                        kFundacaoAnual =
                            _algodaoFundacao.KAlgodaoSemeadura(
                                exigencia,
                                produtividade);

                        kCoberturaAnual =
                            _algodaoFundacao.KAlgodaoCobertura(
                                exigencia,
                                produtividade);

                        if (kCoberturaAnual > 0)
                        {
                            aplicacoesAnuais.Add(CriarAplicacao(
                                "Cobertura de potássio",
                                0,
                                kCoberturaAnual));
                        }
                    }
                    else
                    {
                        kFundacaoAnual = kAlgodaoTotal;
                    }
                    break;

                // =================================================
                // SORGO
                // =================================================
                case 10:
                    nFundacaoAnual = _sorgoFundacao.Nsorgo();

                    pFundacaoAnual = _sorgoFundacao.Fsorgo(
                        exigencia,
                        produtividade);

                    kFundacaoAnual = _sorgoFundacao.Ksorgo(
                        exigencia,
                        produtividade);

                    double nSorgoPrimeira =
                        _sorgoCobertura.NPrimeiraCoberturaSorgo(
                            produtividade,
                            argila);

                    double nSorgoSegunda =
                        _sorgoCobertura.NSegundaCoberturaSorgo(
                            produtividade,
                            argila);

                    if (nSorgoPrimeira > 0)
                    {
                        aplicacoesAnuais.Add(CriarAplicacao(
                            "Primeira cobertura",
                            nSorgoPrimeira,
                            0));
                    }

                    if (nSorgoSegunda > 0)
                    {
                        aplicacoesAnuais.Add(CriarAplicacao(
                            "Segunda cobertura",
                            nSorgoSegunda,
                            0));
                    }

                    nCoberturaAnual =
                        nSorgoPrimeira + nSorgoSegunda;
                    break;

                default:
                    throw new ArgumentException(
                        "Esta cultura ainda não possui regras agronômicas implementadas.");
            }

            return CriarResultado(
                request,
                cultura.Nome,
                areaHa,
                argila,
                interpretacao.K,
                interpretacaoK,
                interpretacaoP,
                potassioAdequado,
                nFundacaoAnual,
                pFundacaoAnual,
                kFundacaoAnual,
                nCoberturaAnual,
                kCoberturaAnual,
                aplicacoes: aplicacoesAnuais);
        }

        private static void ValidarProdutividade(
            int culturaId,
            double produtividade)
        {
            if (produtividade <= 0)
            {
                throw new ArgumentException(
                    "A produtividade deve ser maior que zero.");
            }

            bool valida = culturaId switch
            {
                1 => produtividade == 6 ||
                     produtividade == 8 ||
                     produtividade == 10 ||
                     produtividade == 12,

                2 => produtividade == 3 ||
                     produtividade == 4 ||
                     produtividade == 5,

                3 => produtividade == 3 ||
                     produtividade == 4 ||
                     produtividade == 5,

                5 => produtividade == 3 ||
                     produtividade == 4 ||
                     produtividade == 5,

                7 => produtividade == 20 ||
                     produtividade == 30,

                8 => produtividade == 2 ||
                     produtividade == 3,

                9 => produtividade == 3 ||
                     produtividade == 4 ||
                     produtividade == 5 ||
                     produtividade == 6,

                10 => produtividade == 4 ||
                      produtividade == 5 ||
                      produtividade == 6,

                6 => true,

                _ => false
            };

            if (!valida)
            {
                throw new ArgumentException(
                    "A produtividade selecionada não está disponível para esta cultura.");
            }
        }

        private static string ExigenciaAltoOuBaixo(
            string interpretacaoP)
        {
            return interpretacaoP.Equals(
                "Alto",
                StringComparison.OrdinalIgnoreCase)
                    ? "Alto"
                    : "Baixo";
        }

        private static AplicacaoNitrogenioMilho CriarAplicacao(
            string epoca,
            double nitrogenio,
            double potassio)
        {
            return new AplicacaoNitrogenioMilho
            {
                Epoca = epoca,
                Percentual = 0,
                DoseNitrogenio = nitrogenio,
                DosePotassio = potassio
            };
        }

        private static AdubacaoAnualResultado CriarResultado(
            AdubacaoAnualRequest request,
            string nomeCultura,
            double areaHa,
            double argila,
            double potassioInterpretado,
            string interpretacaoK,
            string interpretacaoP,
            bool potassioAdequado,
            double nFundacao,
            double pFundacao,
            double kFundacao,
            double nCobertura,
            double kCobertura,
            List<AplicacaoNitrogenioMilho>? aplicacoes = null,
            AdubacaoFeijaoResultado? recomendacaoFeijao = null,
            ResultadoAdubacaoMelancia? recomendacaoMelancia = null)
        {
            return new AdubacaoAnualResultado
            {
                AnaliseId = request.AnaliseId,
                CulturaAnualId = request.CulturaAnualId,
                Cultura = nomeCultura,

                ProdutividadeTonHa =
                    request.CulturaAnualId == 4
                        ? 0
                        : request.ProdutividadeTonHa,

                AreaHa = areaHa,
                ArgilaPercentual = argila,

                PotassioInterpretado = potassioInterpretado,
                InterpretacaoPotassio = interpretacaoK,
                InterpretacaoFosforo = interpretacaoP,
                PotassioAdequado = potassioAdequado,

                NitrogenioFundacao = nFundacao,
                FosforoFundacao = pFundacao,
                PotassioFundacao = kFundacao,

                NitrogenioCobertura = nCobertura,
                PotassioCobertura = kCobertura,

                Aplicacoes = aplicacoes ?? new(),

                RecomendacaoFeijao = recomendacaoFeijao,
                RecomendacaoMelancia = recomendacaoMelancia
            };
        }

        // =========================================================
        // FORMULAÇÃO PELO SIMPLEX
        // =========================================================
        public async Task<FormulacaoMilhoFaseResultado>
            CalcularFormulacaoFase(
                int analiseId,
                int culturaAnualId,
                string usuarioId,
                SimplexEntrada entrada,
                double populacaoPadraoHa,
                double populacaoAtualHa)
        {
            if (analiseId <= 0)
                throw new ArgumentException(
                    "Selecione uma análise de solo válida.");

            if (culturaAnualId <= 0)
                throw new ArgumentException(
                    "Selecione uma cultura anual válida.");

            if (string.IsNullOrWhiteSpace(usuarioId))
                throw new ArgumentException(
                    "Não foi possível identificar o usuário.");

            if (entrada == null)
                throw new ArgumentException(
                    "Informe os dados da formulação.");

            var cultura = _culturas.ObterPorId(culturaAnualId);

            if (cultura == null)
                throw new ArgumentException(
                    "Cultura anual não encontrada.");

            var analise = await _supabase.BuscarAnalise(
                analiseId,
                usuarioId);

            if (analise == null)
                throw new ArgumentException(
                    "Análise não encontrada ou não pertence ao usuário.");

            double areaHa = Convert.ToDouble(analise.area);

            if (areaHa <= 0)
                throw new ArgumentException(
                    "A área cadastrada deve ser maior que zero.");

            bool ehMilho = cultura.Id == 1;
            bool ehFeijao = cultura.Id == 2;
            bool ehMelancia = cultura.Id == 4;
            bool ehMandioca = cultura.Id == 7;

            // Milho, feijão, melancia e mandioca utilizam população.
            if (ehMilho || ehFeijao || ehMelancia || ehMandioca)
            {
                ValidarPopulacoes(
                    populacaoPadraoHa,
                    populacaoAtualHa);
            }

            if (ehMilho)
            {
                return _formulacaoMilhoService.CalcularFase(
                    entrada,
                    areaHa,
                    populacaoPadraoHa,
                    populacaoAtualHa);
            }

            if (ehFeijao)
            {
                return _formulacaoFeijaoService.CalcularFase(
                    entrada,
                    areaHa,
                    populacaoPadraoHa,
                    populacaoAtualHa);
            }

            if (ehMelancia || ehMandioca)
            {
                return _formulacaoCulturaAnualService.CalcularFase(
                    entrada,
                    areaHa,
                    cultura.Id,
                    populacaoPadraoHa,
                    populacaoAtualHa);
            }

            return _formulacaoCulturaAnualService.CalcularFase(
                entrada,
                areaHa,
                cultura.Id);
        }

        private static void ValidarPopulacoes(
            double populacaoPadraoHa,
            double populacaoAtualHa)
        {
            if (populacaoPadraoHa <= 0 ||
                populacaoAtualHa <= 0)
            {
                throw new ArgumentException(
                    "As populações padrão e atual devem ser maiores que zero para esta cultura.");
            }
        }
    }
}
