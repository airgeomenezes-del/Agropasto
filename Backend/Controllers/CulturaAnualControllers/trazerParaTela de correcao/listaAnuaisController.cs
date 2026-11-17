
using Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Backend.Pagamentos.Filtros;

namespace Backend.Controllers
{
    [Authorize]
    [ExigirAssinatura]
    [ApiController]
    [Route("api/correcao-solo/culturas-anuais")]   
    public class CulturasAnuaisController : ControllerBase
    {
        private readonly CulturasAnuaisService _culturas;

        public CulturasAnuaisController(
            CulturasAnuaisService culturas)
        {
            _culturas = culturas;
        }

        // =========================================
        // 1. LISTAR CULTURAS ANUAIS
        // GET: api/correcao-solo/culturas-anuais
        // =========================================
        [HttpGet]
        public IActionResult Listar()
        {
            var culturas = _culturas.Listar();

            return Ok(culturas);
        }

        // =========================================
        // 2. OBTER CULTURA POR ID
        // GET: api/correcao-solo/culturas-anuais/1
        // =========================================
        [HttpGet("{id:int}")]
        public IActionResult ObterPorId(int id)
        {
            if (id <= 0)
            {
                return BadRequest(new
                {
                    mensagem = "Informe um ID de cultura válido."
                });
            }

            var cultura = _culturas.ObterPorId(id);

            if (cultura == null)
            {
                return NotFound(new
                {
                    mensagem = "Cultura anual não encontrada."
                });
            }

            return Ok(cultura);
        }
    }
}
