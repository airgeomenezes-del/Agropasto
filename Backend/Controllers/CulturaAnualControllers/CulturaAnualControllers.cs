
using Agropasto.Caches;
using Backend.Milho;
using Backend.Services;
using Backend.Transferencias;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Backend.Pagamentos.Filtros;

namespace Backend.Controllers
{
    [Authorize]
    [ExigirAssinatura]
    [ApiController]
    [Route("api/adubacao-anual")]   
    public class AdubacaoAnualController : ControllerBase
    {
        private readonly AdubacaoAnualService _adubacao;

        public AdubacaoAnualController(
            AdubacaoAnualService adubacao)
        {
            _adubacao = adubacao;
        }

        private string? ObterUsuarioId()
        {
            return User.FindFirstValue("sub")
                ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        }

        // =========================================
        // 1. CALCULAR RECOMENDAÇÃO DE ADUBAÇÃO
        // =========================================
        [HttpPost("calcular")]
        public async Task<ActionResult<AdubacaoAnualResultado>> Calcular(
            [FromBody] AdubacaoAnualRequest request)
        {
            if (request == null)
            {
                return BadRequest(new
                {
                    mensagem = "Informe os dados da adubação."
                });
            }

            string? usuarioId = ObterUsuarioId();

            if (string.IsNullOrWhiteSpace(usuarioId))
            {
                return Unauthorized(new
                {
                    mensagem = "Usuário autenticado não identificado."
                });
            }

            try
            {
                var resultado = await _adubacao.Calcular(
                    request,
                    usuarioId);

                return Ok(resultado);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    mensagem = ex.Message
                });
            }
            catch (Exception)
            {
                return StatusCode(500, new
                {
                    mensagem = "Erro interno ao calcular a adubação anual."
                });
            }
        }

        // =========================================
        // 2. FORMULAR UMA FASE DA ADUBAÇÃO
        // =========================================
        [HttpPost("formular-fase")]
        public async Task<ActionResult<FormulacaoMilhoFaseResultado>>
            FormularFase(
                [FromBody] FormularFaseAnualRequest request)
        {
            if (request == null)
            {
                return BadRequest(new
                {
                    mensagem = "Informe os dados da formulação."
                });
            }

            if (request.AnaliseId <= 0 ||
                request.CulturaAnualId <= 0)
            {
                return BadRequest(new
                {
                    mensagem = "Informe uma análise e uma cultura válidas."
                });
            }

            string? usuarioId = ObterUsuarioId();

            if (string.IsNullOrWhiteSpace(usuarioId))
            {
                return Unauthorized(new
                {
                    mensagem = "Usuário autenticado não identificado."
                });
            }

            try
            {
                var resultado =
                    await _adubacao.CalcularFormulacaoFase(
                        request.AnaliseId,
                        request.CulturaAnualId,
                        usuarioId,
                        request.Entrada,
                        request.PopulacaoPadraoHa,
                        request.PopulacaoAtualHa);

                if (resultado == null)
                {
                    return BadRequest(new
                    {
                        mensagem = "Não foi possível calcular a formulação."
                    });
                }

                if (resultado.Status != "Ótimo")
                {
                    return BadRequest(new
                    {
                        mensagem =
                            "Não foi encontrada uma formulação viável " +
                            "para as exigências e os limites informados.",
                        resultado
                    });
                }

                return Ok(resultado);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    mensagem = ex.Message
                });
            }
            catch (Exception)
            {
                return StatusCode(500, new
                {
                    mensagem = "Erro interno ao formular a adubação da fase."
                });
            }
        }
    }
}
