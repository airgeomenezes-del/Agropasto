using Agropasto.Caches;
using Backend.Pagamentos.Filtros;
using Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace Backend.Controllers
{

    [Authorize]
    [ExigirAssinatura]
    [ApiController]
    [Route("api/Adubacao")]
    public class FormulacaoController : ControllerBase
    {
        private readonly FormulacaoService _formulacaoService;

        public FormulacaoController(
            FormulacaoService formulacaoService)
        {
            _formulacaoService = formulacaoService;
        }

        [HttpPost("calcular")]
        public IActionResult Calcular(
            [FromBody] SimplexEntrada entrada)
        {
            var resultado =
                _formulacaoService.Calcular(entrada);

            if (resultado.Status != "Ótimo")
            {
                return BadRequest(resultado);
            }

            return Ok(resultado);
        }
    }
}