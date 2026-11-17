using Backend.Services;
using Backend.Transferencias;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Backend.Pagamentos.Filtros;

namespace Backend.Controllers
{
    [Authorize]
    [ExigirAssinatura]
    [ApiController]
    [Route("api/recomendacao-adubacao")]    
    public class RecomendacaoAdubacaoController : ControllerBase
    {
        private readonly RecomendacaoAdubacaoService _service;

        public RecomendacaoAdubacaoController(
            RecomendacaoAdubacaoService service)
        {
            _service = service;
        }

        [HttpPost]
        public async Task<IActionResult> Gerar(
            RecomendacaoAdubacaoRequest request)
        {
            var usuarioId =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(usuarioId))
                return Unauthorized();

            try
            {
                var resultado =
                    await _service.GerarRecomendacao(
                        request.AnaliseId,
                        request.ForrageiraId,
                        usuarioId,
                        request.Sistema);

                return Ok(resultado);
            }
            catch (Exception ex)
            {
                Console.WriteLine("====================================");
                Console.WriteLine("ERRO EM RECOMENDACAO ADUBACAO");
                Console.WriteLine(ex.ToString());
                Console.WriteLine("====================================");

                return BadRequest(new
                {
                    erro = ex.Message,
                    detalhe = ex.InnerException?.Message
                });
            }
        }
    }
}