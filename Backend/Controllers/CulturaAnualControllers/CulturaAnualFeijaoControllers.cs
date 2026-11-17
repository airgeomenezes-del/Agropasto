
using Backend.ClassesDadosTemporarios.CulturaAnual;
using Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
/*
namespace Backend.Controllers
{
    [ApiController]
    [Route("api/adubacao-feijao")]
    [Authorize]
    public class AdubacaoFeijaoController : ControllerBase
    {
        private readonly SupabaseService _supabaseService;
        private readonly FeijaoS _feijao;

        public AdubacaoFeijaoController(
            SupabaseService supabaseService,
            FeijaoS feijao)
        {
            _supabaseService = supabaseService;
            _feijao = feijao;
        }

        [HttpPost("calcular")]
        public async Task<IActionResult> Calcular(
            [FromBody] CalcularAdubacaoFeijaoRequest request)
        {
            // Identifica o usuário autenticado
            var usuarioId =
                User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue("sub");

            if (string.IsNullOrWhiteSpace(usuarioId))
                return Unauthorized(new
                {
                    mensagem = "Usuário não autenticado."
                });

            if (request.AnaliseId <= 0)
                return BadRequest(new
                {
                    mensagem = "Informe uma análise de solo válida."
                });

            // Valida o regime hídrico usado para escolher
            // a interpretação de fósforo.
            var regime = request.RegimeHidrico?.Trim();

            if (!string.Equals(
                    regime, "Sequeiro",
                    StringComparison.OrdinalIgnoreCase)
                &&
                !string.Equals(
                    regime, "Irrigado",
                    StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new
                {
                    mensagem =
                        "O regime hídrico deve ser Sequeiro ou Irrigado."
                });
            }

            // 1. Busca a análise pertencente ao usuário
            var analise = await _supabaseService.BuscarAnalise(
                request.AnaliseId,
                usuarioId);

            if (analise == null)
                return NotFound(new
                {
                    mensagem =
                        "Análise de solo não encontrada para este usuário."
                });

            // 2. Obtém a interpretação salva ou calcula uma nova
            var interpretacao =
                await _supabaseService.InterpretarAnalise(
                    request.AnaliseId,
                    usuarioId);

            if (interpretacao == null)
                return NotFound(new
                {
                    mensagem =
                        "Não foi possível obter a interpretação do solo."
                });

            // 3. Seleciona a classificação correta de fósforo
            var interpretacaoFosforo =
                string.Equals(
                    regime,
                    "Irrigado",
                    StringComparison.OrdinalIgnoreCase)
                ? interpretacao.P_Irrigado_Interpretacao
                : interpretacao.P_Sequeiro_Interpretacao;

            var interpretacaoPotassio =
                interpretacao.K_Interpretacao;

            if (string.IsNullOrWhiteSpace(interpretacaoFosforo))
                return BadRequest(new
                {
                    mensagem =
                        "A interpretação de fósforo para esse regime " +
                        "não está disponível."
                });

            if (string.IsNullOrWhiteSpace(interpretacaoPotassio))
                return BadRequest(new
                {
                    mensagem =
                        "A interpretação de potássio não está disponível."
                });

            // 4. Monta os dados de entrada do cálculo.
            // Os dados químicos vêm do banco, não do frontend.
            var dados = new AdubacaoFeijaoRequest
            {
                ExpectativaProducao = request.ExpectativaProducao,
                PotencialRespostaN = request.PotencialRespostaN,
                GessagemRealizada = request.GessagemRealizada
            };

            try
            {
                // 5. Calcula a recomendação
                var resultado = _feijao.ChamarAdubacaoFeijao(
                    dados,
                    analise,
                    interpretacaoFosforo,
                    interpretacaoPotassio);

                // 6. Retorna o resultado para o frontend
                return Ok(new
                {
                    cultura = "Feijão",
                    analiseId = request.AnaliseId,
                    regimeHidrico = regime,
                    interpretacaoFosforo,
                    interpretacaoPotassio,
                    resultado
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    mensagem = ex.Message
                });
            }
        }
    }

    public class CalcularAdubacaoFeijaoRequest
    {
        public int AnaliseId { get; set; }

        public double ExpectativaProducao { get; set; }

        // Sequeiro ou Irrigado
        public string RegimeHidrico { get; set; } = "Sequeiro";

        // Alto, Normal ou Baixo
        public string PotencialRespostaN { get; set; } = "Normal";

        public bool GessagemRealizada { get; set; }
    }
}*/
