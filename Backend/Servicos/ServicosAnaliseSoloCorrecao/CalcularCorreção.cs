
using Backend.Services;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Backend.Controllers
{
    public class CalcularCorrecao
    {
        private readonly CorrecaoSoloService _correcaoSoloService;

        public CalcularCorrecao(
            CorrecaoSoloService correcaoSoloService)
        {
            _correcaoSoloService = correcaoSoloService;
        }

        public async Task<IActionResult> CalcularAsync(
            CorrecaoSoloRequest request,
            ClaimsPrincipal user)
        {
            if (request == null)
            {
                return new BadRequestObjectResult(
                    "A requisição não foi informada.");
            }

            if (request.AnaliseId <= 0)
            {
                return new BadRequestObjectResult(
                    "A análise informada é inválida.");
            }

            // Deve ser selecionada exatamente uma opção:
            // forrageira OU cultura anual.
            bool temForrageira = request.ForrageiraId > 0;
            bool temCultura = request.CulturaAnualId > 0;

            if (temForrageira == temCultura)
            {
                return new BadRequestObjectResult(
                    "Selecione uma forrageira ou uma cultura anual, mas não ambas.");
            }

            if (request.Prnt <= 0 || request.Prnt > 100)
            {
                return new BadRequestObjectResult(
                    "O PRNT deve ser maior que zero e não pode ultrapassar 100%.");
            }

            if (request.SaturacaoDesejada <= 0 ||
                request.SaturacaoDesejada > 100)
            {
                return new BadRequestObjectResult(
                    "A saturação desejada deve estar entre 0 e 100%.");
            }

            string? usuarioId =
                user.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(usuarioId))
            {
                return new UnauthorizedResult();
            }

            try
            {
                var resultado = await _correcaoSoloService.Calcular(
                    analiseId: request.AnaliseId,
                    usuarioId: usuarioId,
                    forrageiraId: request.ForrageiraId,
                    culturaAnualId: request.CulturaAnualId,
                    saturacaoDesejada: request.SaturacaoDesejada,
                    prnt: request.Prnt,
                    superficieCalagem: request.SuperficieCalagem,
                    incorporacaoCalagem: request.IncorporacaoCalagem,
                    superficieGessagem: request.SuperficieGessagem,
                    incorporacaoGessagem: request.IncorporacaoGessagem
                );

                if (resultado == null)
                {
                    return new NotFoundObjectResult(
                        "Não foi possível encontrar a análise, a interpretação ou a opção de cultivo selecionada.");
                }

                return new OkObjectResult(new
                {
                    SaturacaoDesejada = resultado.saturacao_desejada,
                    NecessidadeCalagem = resultado.necessidade_calagem,
                    NecessidadeGessagem = resultado.necessidade_gessagem,
                    NecessidadeCalagemTotal = resultado.necessidade_calagem_total,
                    NecessidadeGessagemTotal = resultado.necessidade_gessagem_total
                });
            }
            catch (ArgumentException ex)
            {
                return new BadRequestObjectResult(ex.Message);
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    $"Erro em CalcularCorrecao: {ex}");

                return new ObjectResult(new
                {
                    sucesso = false,
                    erro = "Erro ao calcular correção do solo.",
                    detalhe = ex.Message
                })
                {
                    StatusCode = StatusCodes.Status500InternalServerError
                };
            }
        }
    }
}
