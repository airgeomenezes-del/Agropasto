
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Agropasto.Caches;
using Agropasto.ClassesDadosTemporarios.CachesSimplexForagem;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Agropasto.Services
{
    public class TestarSimplexAnualService
    {
        private readonly HttpClient _http;
        private readonly AuthState _authState;
        private readonly SessionService _session;            

        private const int CulturaMilhoId = 1;
        private const int CulturaFeijaoId = 2;
        private const int CulturaMelanciaId = 4;
        private const int CulturaLeguminosasAdubosVerdesId = 6;
        private const int CulturaMandiocaId = 7;

        private const double ProdutividadeLeguminosasTonHa = 1;

        private static readonly JsonSerializerOptions JsonOptions =
            new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

        public TestarSimplexAnualService(
            HttpClient http,
            AuthState authState,
            SessionService session)
        {
            _http = http;
            _authState = authState;
            _session = session;
        }

        public bool Carregando { get; private set; } = true;
        public bool CalculandoRecomendacao { get; private set; }

        public string Erro { get; private set; } = "";
        public string Aviso { get; private set; } = "";

        public double ProdutividadeTonHa { get; set; } = 6;

        public double EspacamentoPlantas { get; set; } = 0.23;
        public double EspacamentoLinhas { get; set; } = 0.60;

        public bool PlantioDireto { get; set; }
        public bool Irrigado { get; set; }

        public string PotencialRespostaN { get; set; } = "Normal";
        public bool GessagemRealizada { get; set; }

        public int AnaliseId { get; private set; }
        public int CulturaAnualId { get; private set; }

        public bool EhMelancia =>
            CulturaAnualId == CulturaMelanciaId;

        public bool EhLeguminosaOuAduboVerde =>
            CulturaAnualId == CulturaLeguminosasAdubosVerdesId;

        public bool ExigeControlePopulacao =>
            CulturaAnualId == CulturaMilhoId ||
            CulturaAnualId == CulturaFeijaoId ||
            CulturaAnualId == CulturaMelanciaId ||
            CulturaAnualId == CulturaMandiocaId;

        public string NomeCulturaSelecionada =>
            CulturaAnualId switch
            {
                1 => "milho",
                2 => "feijão",
                3 => "arroz",
                4 => "melancia",
                5 => "soja",
                6 => "leguminosas e adubos verdes",
                7 => "mandioca",
                8 => "milheto",
                9 => "algodão",
                10 => "sorgo",
                _ => "cultura anual"
            };

        public List<double> ProdutividadesDisponiveis =>
            CulturaAnualId switch
            {
                1 => new() { 6, 8, 10, 12 },
                2 => new() { 3, 4, 5 },
                3 => new() { 3, 4, 5 },
                5 => new() { 3, 4, 5 },
                7 => new() { 20, 30 },
                8 => new() { 2, 3 },
                9 => new() { 3, 4, 5, 6 },
                10 => new() { 4, 5, 6 },
                _ => new()
            };

        // População padrão por hectare.
        // Melancia: espaçamento de 3,00 x 0,80 m.
        public double PopulacaoPadraoHa =>
            CulturaAnualId switch
            {
                1 => CalcularPopulacao(0.60, 0.23),
                2 => CalcularPopulacao(1.00, 0.60),
                4 => CalcularPopulacao(3.00, 0.80),
                7 => CalcularPopulacao(1.00, 0.60),
                _ => 0
            };

        // População real conforme os espaçamentos informados.
        public double PopulacaoAtualHa =>
            CalcularPopulacao(
                EspacamentoLinhas,
                EspacamentoPlantas);

        public List<Fertilizante> Fertilizantes { get; private set; }
            = new();

        public List<TesteFormulacaoAnual> Fases { get; private set; }
            = new();

        public AdubacaoAnualResultado? Recomendacao { get; private set; }

        public bool ExibirSistemaCultivo =>
            CulturaAnualId == 1 ||
            CulturaAnualId == 2;

        public bool ExibirCultivoIrrigado =>
            CulturaAnualId == 1 ||
            CulturaAnualId == 2 ||
            CulturaAnualId == 3;

        private static double CalcularPopulacao(
            double espacamentoLinhas,
            double espacamentoPlantas)
        {
            if (espacamentoLinhas <= 0 ||
                espacamentoPlantas <= 0)
            {
                return 0;
            }

            return 10000.0 /
                (espacamentoLinhas * espacamentoPlantas);
        }

        public double CalcularPopulacaoFeijao(
            double espacamentoLinhas,
            double espacamentoPlantas)
        {
            return CalcularPopulacao(
                espacamentoLinhas,
                espacamentoPlantas);
        }

        private static double Arredondar(double valor)
        {
            return Math.Round(
                valor,
                2,
                MidpointRounding.AwayFromZero);
        }

        // =====================================================
        // LIMPAR TODOS OS DADOS TEMPORÁRIOS DA TELA
        // =====================================================

        public void LimparEstado()
        {
            // Identificação
            AnaliseId = 0;
            CulturaAnualId = 0;

            // Estado da página
            Carregando = true;
            CalculandoRecomendacao = false;

            // Mensagens
            Erro = "";
            Aviso = "";

            // Parâmetros de cultivo
            ProdutividadeTonHa = 6;

            EspacamentoPlantas = 0.23;
            EspacamentoLinhas = 0.60;

            PlantioDireto = false;
            Irrigado = false;

            PotencialRespostaN = "Normal";
            GessagemRealizada = false;

            // Fertilizantes carregados
            Fertilizantes.Clear();

            // Fases e respectivas formulações
            Fases.Clear();

            // Recomendação agronômica
            Recomendacao = null;

        }

        public async Task InicializarAsync(
            int? analiseId,
            int? culturaAnualId,
            NavigationManager navigation)
        {
            try
            {
                bool sessaoValida =
                    await _session.VerificarSessao();

                if (!sessaoValida)
                {
                    navigation.NavigateTo("/LOGIN");
                    return;
                }

                var token = _authState.Sessao?.AccessToken;

                if (string.IsNullOrWhiteSpace(token))
                {
                    Erro = "Token de autenticação não encontrado.";
                    return;
                }

                if (!analiseId.HasValue || analiseId.Value <= 0)
                {
                    Erro = "O identificador da análise não foi informado.";
                    return;
                }

                if (!culturaAnualId.HasValue ||
                    culturaAnualId.Value <= 0)
                {
                    Erro = "O identificador da cultura anual não foi informado.";
                    return;
                }

                AnaliseId = analiseId.Value;
                CulturaAnualId = culturaAnualId.Value;

                ConfigurarValoresIniciais();

                _http.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", token);

                var resposta = await _http.GetAsync(
                "api/fertilizantes");

                if (!resposta.IsSuccessStatusCode)
                {
                    string mensagem =
                        await resposta.Content.ReadAsStringAsync();

                    Erro = $"Erro ao carregar fertilizantes: {mensagem}";
                    return;
                }

                Fertilizantes =
                    await resposta.Content.ReadFromJsonAsync<List<Fertilizante>>()
                    ?? new List<Fertilizante>();

                if (Fertilizantes.Count == 0)
                {
                    Aviso = "A API não retornou fertilizantes cadastrados.";
                }
            }
            catch (Exception ex)
            {
                Erro = $"Erro ao inicializar a página: {ex.Message}";
            }
            finally
            {
                Carregando = false;
            }
        }

        private void ConfigurarValoresIniciais()
        {
            switch (CulturaAnualId)
            {
                case 1:
                    EspacamentoLinhas = 0.60;
                    EspacamentoPlantas = 0.23;
                    ProdutividadeTonHa = 6;
                    break;

                case 2:
                    EspacamentoLinhas = 1.00;
                    EspacamentoPlantas = 0.60;
                    ProdutividadeTonHa = 3;
                    break;

                case 3:
                    ProdutividadeTonHa = 3;
                    break;

                case 4:
                    EspacamentoLinhas = 3.00;
                    EspacamentoPlantas = 0.80;
                    ProdutividadeTonHa = 0;
                    break;

                case 5:
                    ProdutividadeTonHa = 3;
                    break;

                case 6:
                    ProdutividadeTonHa =
                        ProdutividadeLeguminosasTonHa;
                    break;

                case 7:
                    EspacamentoLinhas = 1.00;
                    EspacamentoPlantas = 0.60;
                    ProdutividadeTonHa = 20;
                    break;

                case 8:
                    ProdutividadeTonHa = 2;
                    break;

                case 9:
                    ProdutividadeTonHa = 3;
                    break;

                case 10:
                    ProdutividadeTonHa = 4;
                    break;

                default:
                    Erro = "Cultura anual não reconhecida.";
                    break;
            }
        }

        public async Task CarregarRecomendacaoAsync()
        {
            Erro = "";
            Aviso = "";
            Recomendacao = null;
            Fases.Clear();

            if (AnaliseId <= 0 || CulturaAnualId <= 0)
            {
                Erro = "Análise de solo ou cultura anual inválida.";
                return;
            }

            if (EhMelancia)
            {
                ProdutividadeTonHa = 0;
            }
            else if (EhLeguminosaOuAduboVerde)
            {
                ProdutividadeTonHa =
                    ProdutividadeLeguminosasTonHa;
            }
            else if (ProdutividadeTonHa <= 0)
            {
                Erro = "A produtividade deve ser maior que zero.";
                return;
            }

            if (!EhMelancia &&
                !EhLeguminosaOuAduboVerde &&
                ProdutividadesDisponiveis.Count > 0 &&
                !ProdutividadesDisponiveis.Contains(ProdutividadeTonHa))
            {
                Erro =
                    "A produtividade selecionada não está disponível para esta cultura.";
                return;
            }

            if (ExigeControlePopulacao &&
                (EspacamentoPlantas <= 0 ||
                 EspacamentoLinhas <= 0))
            {
                Erro = "Os espaçamentos devem ser maiores que zero.";
                return;
            }

            try
            {
                CalculandoRecomendacao = true;

                var request = new AdubacaoAnualRequest
                {
                    AnaliseId = AnaliseId,
                    CulturaAnualId = CulturaAnualId,

                    ProdutividadeTonHa = EhMelancia
                        ? 0
                        : EhLeguminosaOuAduboVerde
                            ? ProdutividadeLeguminosasTonHa
                            : ProdutividadeTonHa,

                    PlantioDireto = PlantioDireto,
                    Irrigado = Irrigado,
                    PotencialRespostaN = PotencialRespostaN,
                    GessagemRealizada = GessagemRealizada
                };

                var resposta = await _http.PostAsJsonAsync(
                "api/adubacao-anual/calcular",
                request);

                string conteudo =
                    await resposta.Content.ReadAsStringAsync();

                if (!resposta.IsSuccessStatusCode)
                {
                    Aviso = LerMensagem(conteudo)
                        ?? $"Erro ao calcular recomendação: {conteudo}";
                    return;
                }

                Recomendacao =
                    JsonSerializer.Deserialize<AdubacaoAnualResultado>(
                        conteudo,
                        JsonOptions);

                if (Recomendacao == null)
                {
                    Aviso = "O backend não retornou a recomendação.";
                    return;
                }

                CriarFases();
            }
            catch (Exception ex)
            {
                Erro = $"Erro ao calcular a recomendação: {ex.Message}";
            }
            finally
            {
                CalculandoRecomendacao = false;
            }
        }

        private void CriarFases()
        {
            Fases.Clear();
            Aviso = "";

            if (Recomendacao == null)
                return;

            var rec = Recomendacao;

            
            // =====================================================
            // MELANCIA: TRÊS FASES INDEPENDENTES
            // =====================================================

            if (rec.CulturaAnualId == CulturaMelanciaId)
            {
                var melancia = rec.RecomendacaoMelancia;

                if (melancia == null)
                {
                    Aviso =
                        "O backend não retornou a recomendação detalhada da melancia. " +
                        "Verifique o retorno RecomendacaoMelancia.";

                    return;
                }

                // Validação dos dados recebidos
                if (melancia.Fundacao == null ||
                    melancia.PrimeiraCobertura == null ||
                    melancia.SegundaCobertura == null)
                {
                    Aviso =
                        "A recomendação da melancia está incompleta. " +
                        "Verifique as três fases no backend.";

                    return;
                }

                // FASE 1 - FUNDAÇÃO
                Fases.Add(CriarFase(
                    "Fundação",
                    "No plantio",
                    melancia.Fundacao.N,
                    melancia.Fundacao.P2O5,
                    melancia.Fundacao.K2O));

                // FASE 2 - PRIMEIRA COBERTURA
                Fases.Add(CriarFase(
                    "Primeira cobertura",
                    "25 dias após o plantio",
                    melancia.PrimeiraCobertura.N,
                    melancia.PrimeiraCobertura.P2O5,
                    melancia.PrimeiraCobertura.K2O));

                // FASE 3 - SEGUNDA COBERTURA
                Fases.Add(CriarFase(
                    "Segunda cobertura",
                    "40 dias após o plantio",
                    melancia.SegundaCobertura.N,
                    melancia.SegundaCobertura.P2O5,
                    melancia.SegundaCobertura.K2O));

                return;
            }

            // =====================================================
            // FEIJÃO: RECOMENDAÇÃO DETALHADA
            // =====================================================

            if (rec.CulturaAnualId == CulturaFeijaoId)
            {
                var feijao = rec.RecomendacaoFeijao;

                if (feijao == null)
                {
                    Aviso =
                        "A recomendação detalhada do feijão não foi retornada pelo backend.";
                    return;
                }

                Fases.Add(CriarFase(
                    "Fundação",
                    "Adubação de fundação",
                    feijao.NSemeadura,
                    feijao.PSemeadura,
                    feijao.KSemeadura));

                if (feijao.NCobertura > 0 ||
                    feijao.KCobertura > 0)
                {
                    Fases.Add(CriarFase(
                        "Cobertura",
                        "Adubação de cobertura",
                        feijao.NCobertura,
                        0,
                        feijao.KCobertura));
                }

                return;
            }

            // =====================================================
            // DEMAIS CULTURAS: FUNDAÇÃO
            // =====================================================

            Fases.Add(CriarFase(
                "Fundação",
                "Adubação de fundação",
                rec.NitrogenioFundacao,
                rec.FosforoFundacao,
                rec.PotassioFundacao));

            // LEGUMINOSAS: somente fundação.
            if (rec.CulturaAnualId ==
                CulturaLeguminosasAdubosVerdesId)
            {
                return;
            }

            // =====================================================
            // CULTURAS COM APLICAÇÕES DETALHADAS
            // =====================================================

            if (rec.Aplicacoes != null &&
                rec.Aplicacoes.Count > 0)
            {
                foreach (var aplicacao in rec.Aplicacoes)
                {
                    double n = Math.Max(
                        0,
                        Arredondar(aplicacao.DoseNitrogenio));

                    double k = Math.Max(
                        0,
                        Arredondar(aplicacao.DosePotassio));

                    if (n <= 0 && k <= 0)
                        continue;

                    string nome =
                        string.IsNullOrWhiteSpace(aplicacao.Epoca)
                            ? "Adubação de cobertura"
                            : aplicacao.Epoca;

                    Fases.Add(CriarFase(
                        "Cobertura",
                        nome,
                        n,
                        0,
                        k));
                }

                return;
            }

            // =====================================================
            // COBERTURA GENÉRICA
            // =====================================================

            if (rec.NitrogenioCobertura > 0 ||
                rec.PotassioCobertura > 0)
            {
                Fases.Add(CriarFase(
                    "Cobertura",
                    "Adubação de cobertura",
                    rec.NitrogenioCobertura,
                    0,
                    rec.PotassioCobertura));
            }
        }

        private static TesteFormulacaoAnual CriarFase(
     string tipo,
     string nome,
     double nitrogenio,
     double fosforo,
     double potassio)
        {
            return new TesteFormulacaoAnual
            {
                Tipo = tipo,
                Nome = nome,

                Entrada = new SimplexEntrada
                {
                    Exigencia = new ExigenciaEntrada
                    {
                        NMin = Math.Max(0, Arredondar(nitrogenio)),
                        NMax = 1000,

                        PMin = Math.Max(0, Arredondar(fosforo)),
                        PMax = 1000,

                        KMin = Math.Max(0, Arredondar(potassio)),
                        KMax = 1000,

                        SMin = 0,
                        SMax = 1000
                    },

                    QuantidadeMaximaMistura = 10000,

                    Fertilizantes = new List<FertilizanteEntrada>()
                },

                FertilizantesSelecionados = new List<Fertilizante>()
            };
        }

        public bool EstaSelecionado(
            TesteFormulacaoAnual fase,
            int fertilizanteId)
        {
            return fase.FertilizantesSelecionados.Any(
                f => f.id == fertilizanteId);
        }

        public void AlterarSelecao(
            TesteFormulacaoAnual fase,
            Fertilizante fertilizante,
            ChangeEventArgs e)
        {
            bool selecionado =
                e.Value is bool valor && valor;

            if (selecionado)
            {
                if (EstaSelecionado(fase, fertilizante.id))
                    return;

                fase.FertilizantesSelecionados.Add(fertilizante);

                fase.Entrada.Fertilizantes.Add(
                    new FertilizanteEntrada
                    {
                        Nome = fertilizante.produto,
                        Preco = fertilizante.preco_kg,
                        N = fertilizante.Nitrogenio,
                        P = fertilizante.Fósforo,
                        K = fertilizante.Potássio,
                        S = fertilizante.Exofre,
                        QuantidadeMinima = 0,
                        QuantidadeMaxima = 10000
                    });
            }
            else
            {
                RemoverFertilizante(
                    fase,
                    fertilizante.produto);
            }

            fase.Resultado = null;
            Aviso = "";
        }

        public void RemoverFertilizante(
            TesteFormulacaoAnual fase,
            string nome)
        {
            fase.FertilizantesSelecionados.RemoveAll(
                f => string.Equals(
                    f.produto,
                    nome,
                    StringComparison.OrdinalIgnoreCase));

            fase.Entrada.Fertilizantes.RemoveAll(
                f => string.Equals(
                    f.Nome,
                    nome,
                    StringComparison.OrdinalIgnoreCase));

            fase.Resultado = null;
        }

        public async Task CalcularFaseAsync(
            TesteFormulacaoAnual fase)
        {
            Erro = "";
            Aviso = "";
            fase.Resultado = null;

            if (fase.Entrada.Fertilizantes.Count == 0)
            {
                Aviso =
                    $"Selecione pelo menos um fertilizante para {fase.Nome}.";
                return;
            }

            if (fase.Entrada.QuantidadeMaximaMistura <= 0)
            {
                Aviso =
                    "A quantidade máxima da mistura deve ser maior que zero.";
                return;
            }

            foreach (var fertilizante in fase.Entrada.Fertilizantes)
            {
                if (fertilizante.QuantidadeMinima < 0)
                {
                    Aviso =
                        $"A quantidade mínima de {fertilizante.Nome} não pode ser negativa.";
                    return;
                }

                if (fertilizante.QuantidadeMaxima <
                    fertilizante.QuantidadeMinima)
                {
                    Aviso =
                        $"O máximo de {fertilizante.Nome} deve ser maior ou igual ao mínimo.";
                    return;
                }
            }

            var exigencia = fase.Entrada.Exigencia;

            if (exigencia.NMin < 0 ||
                exigencia.PMin < 0 ||
                exigencia.KMin < 0 ||
                exigencia.SMin < 0)
            {
                Aviso =
                    "As exigências nutricionais não podem ser negativas.";
                return;
            }

            if (exigencia.NMax < exigencia.NMin ||
                exigencia.PMax < exigencia.PMin ||
                exigencia.KMax < exigencia.KMin ||
                exigencia.SMax < exigencia.SMin)
            {
                Aviso =
                    "Revise os limites mínimos e máximos dos nutrientes.";
                return;
            }

            // Milho, feijão, melancia e mandioca usam ajuste populacional.
            if (ExigeControlePopulacao &&
                (PopulacaoPadraoHa <= 0 ||
                 PopulacaoAtualHa <= 0))
            {
                Aviso =
                    "Não foi possível calcular a população padrão e atual de plantas.";
                return;
            }

            try
            {
                fase.Calculando = true;

                var request = new FormularFaseAnualRequest
                {
                    AnaliseId = AnaliseId,
                    CulturaAnualId = CulturaAnualId,
                    Entrada = fase.Entrada,

                    PopulacaoPadraoHa = ExigeControlePopulacao
                        ? PopulacaoPadraoHa
                        : 0,

                    PopulacaoAtualHa = ExigeControlePopulacao
                        ? PopulacaoAtualHa
                        : 0
                };

                var resposta = await _http.PostAsJsonAsync(
                "api/adubacao-anual/formular-fase",
                request);

                string conteudo =
                    await resposta.Content.ReadAsStringAsync();

                if (!resposta.IsSuccessStatusCode)
                {
                    Aviso = LerMensagem(conteudo)
                        ?? $"Não foi possível formular a fase {fase.Nome}.";
                    return;
                }

                fase.Resultado =
                    JsonSerializer.Deserialize<FormulacaoMilhoFaseResultadoDto>(
                        conteudo,
                        JsonOptions);

                if (fase.Resultado == null)
                {
                    Aviso = "O backend retornou um resultado vazio.";
                }
                else if (!string.Equals(
                    fase.Resultado.Status,
                    "Ótimo",
                    StringComparison.OrdinalIgnoreCase))
                {
                    Aviso =
                        $"A fase {fase.Nome} não possui uma solução ótima com os limites informados.";
                }
            }
            catch (Exception ex)
            {
                Erro = $"Erro ao formular {fase.Nome}: {ex.Message}";
            }
            finally
            {
                fase.Calculando = false;
            }
        }

        private static string? LerMensagem(string conteudo)
        {
            if (string.IsNullOrWhiteSpace(conteudo))
                return null;

            try
            {
                using var documento = JsonDocument.Parse(conteudo);
                var raiz = documento.RootElement;

                if (raiz.TryGetProperty("mensagem", out var mensagem))
                    return mensagem.GetString();

                if (raiz.TryGetProperty("title", out var titulo))
                    return titulo.GetString();
            }
            catch (JsonException)
            {
                // A resposta não veio em formato JSON.
            }

            return conteudo;
        }
    }

    // =========================================================
    // MODELO DE CADA FASE
    // =========================================================

    public class TesteFormulacaoAnual
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public string Tipo { get; set; } = "";
        public string Nome { get; set; } = "";

        public SimplexEntrada Entrada { get; set; } = new();

        public List<Fertilizante> FertilizantesSelecionados { get; set; }
            = new();

        public FormulacaoMilhoFaseResultadoDto? Resultado { get; set; }

        public bool Calculando { get; set; }
    }

    // =========================================================
    // REQUEST DA RECOMENDAÇÃO
    // =========================================================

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

    // =========================================================
    // RESULTADO DA RECOMENDAÇÃO ANUAL
    // =========================================================

    public class AdubacaoAnualResultado
    {
        public int AnaliseId { get; set; }
        public int CulturaAnualId { get; set; }
        public string Cultura { get; set; } = "";
        public double AreaHa { get; set; }
        public double ProdutividadeTonHa { get; set; }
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

        public AdubacaoFeijaoResultadoDto? RecomendacaoFeijao { get; set; }

        public ResultadoAdubacaoMelanciaDto? RecomendacaoMelancia { get; set; }

        public List<AplicacaoNitrogenioMilhoDto> Aplicacoes { get; set; }
            = new();
    }

    // =========================================================
    // APLICAÇÕES DAS CULTURAS ANUAIS
    // =========================================================

    public class AplicacaoNitrogenioMilhoDto
    {
        public string Epoca { get; set; } = "";
        public double Percentual { get; set; }
        public double DoseNitrogenio { get; set; }
        public double DosePotassio { get; set; }
    }

    // =========================================================
    // RECOMENDAÇÃO DETALHADA DA MELANCIA
    // =========================================================

    public class ResultadoAdubacaoMelanciaDto
    {
        public FaseAdubacaoMelanciaDto Fundacao { get; set; } = new();

        public FaseAdubacaoMelanciaDto PrimeiraCobertura { get; set; } = new();

        public FaseAdubacaoMelanciaDto SegundaCobertura { get; set; } = new();
    }

    public class FaseAdubacaoMelanciaDto
    {
        public string Fase { get; set; } = "";
        public string Momento { get; set; } = "";

        public double N { get; set; }
        public double P2O5 { get; set; }
        public double K2O { get; set; }
    }

    // =========================================================
    // REQUEST PARA FORMULAR UMA FASE
    // =========================================================

    public class FormularFaseAnualRequest
    {
        public int AnaliseId { get; set; }
        public int CulturaAnualId { get; set; }
        public SimplexEntrada Entrada { get; set; } = new();

        public double PopulacaoPadraoHa { get; set; }
        public double PopulacaoAtualHa { get; set; }
    }

    // =========================================================
    // RESULTADO DO SIMPLEX
    // =========================================================

    public class FormulacaoMilhoFaseResultadoDto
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

        public List<FertilizanteMilhoFaseResultadoDto> Fertilizantes { get; set; }
            = new();
    }

    public class FertilizanteMilhoFaseResultadoDto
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

    // =========================================================
    // RECOMENDAÇÃO DETALHADA DO FEIJÃO
    // =========================================================

    public class AdubacaoFeijaoResultadoDto
    {
        public double ProducaoEsperada { get; set; }

        public double NSemeadura { get; set; }
        public double PSemeadura { get; set; }
        public double KSemeadura { get; set; }

        public double NCobertura { get; set; }
        public double KCobertura { get; set; }

        public double SAplicar { get; set; }

        public double NTotal { get; set; }
        public double KTotal { get; set; }

        public string ParcelamentoN { get; set; } = "";
        public string ParcelamentoK { get; set; } = "";
        public string ObservacaoEnxofre { get; set; } = "";
    }


}
