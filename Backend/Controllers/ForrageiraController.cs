using Agropasto.Caches;
using Backend.Services;
using Backend.Transferencias;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/correcao-solo")]
    [Authorize]
    public class CorrecaoSoloController : ControllerBase
    {
        private readonly CorrecaoSoloService _correcaoSoloService;
        private readonly SupabaseService _supabase;
        private readonly ForrageirasSupabase _forrageiras;

        public CorrecaoSoloController(
            CorrecaoSoloService correcaoSoloService,
            SupabaseService supabase,
            ForrageirasSupabase forrageiras)
        {
            _correcaoSoloService = correcaoSoloService;
            _supabase = supabase;
            _forrageiras = forrageiras;
        }


        // ============================================================
        // BUSCAR ANÁLISES DO USUÁRIO
        // GET: api/correcao-solo/analises
        // ============================================================

        [HttpGet("analises")]
        public async Task<IActionResult> BuscarAnalises()
        {
            string? usuarioId =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(usuarioId))
            {
                return Unauthorized();
            }

            try
            {
                var analises =
                    await _supabase.BuscarAnalises(
                        usuarioId);

                return Ok(analises);
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    new
                    {
                        sucesso = false,
                        erro = ex.Message,
                        inner = ex.InnerException?.Message
                    });
            }
        }


        // ============================================================
        // BUSCAR FORRAGEIRAS
        // GET: api/correcao-solo/forrageiras
        // ============================================================

        [HttpGet("forrageiras")]
        public async Task<IActionResult> BuscarForrageiras()
        {
            try
            {
                var forrageiras =
                    await _forrageiras.BuscarForrageiras();

                return Ok(forrageiras);
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    new
                    {
                        sucesso = false,
                        erro = ex.Message,
                        inner = ex.InnerException?.Message
                    });
            }
        }


        // ============================================================
        // CALCULAR CORREÇÃO DO SOLO
        // POST: api/correcao-solo/calcular
        // ============================================================

        [HttpPost("calcular")]
        public async Task<IActionResult> Calcular(
            [FromBody] CorrecaoSoloRequest request)
        {
            if (request.AnaliseId <= 0)
            {
                return BadRequest(
                    "A análise informada é inválida.");
            }

            if (request.ForrageiraId <= 0)
            {
                return BadRequest(
                    "A forrageira informada é inválida.");
            }

            string? usuarioId =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(usuarioId))
            {
                return Unauthorized();
            }

            try
            {
                var resultado =
                    await _correcaoSoloService.Calcular(
                        analiseId:
                            request.AnaliseId,

                        usuarioId:
                            usuarioId,

                        forrageiraId:
                            request.ForrageiraId,

                        prnt:
                            request.Prnt,

                        superficieCalagem:
                            request.SuperficieCalagem,

                        incorporacaoCalagem:
                            request.IncorporacaoCalagem,

                        superficieGessagem:
                            request.SuperficieGessagem,

                        incorporacaoGessagem:
                            request.IncorporacaoGessagem
                    );

                if (resultado == null)
                {
                    return NotFound(
                        "Não foi possível encontrar a análise, " +
                        "a interpretação da análise ou a forrageira.");
                }

                return Ok(resultado);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    new
                    {
                        sucesso = false,
                        erro =
                            $"Erro ao calcular correção do solo: {ex.Message}",
                        inner = ex.InnerException?.Message
                    });
            }
        }
    }


    // ================================================================
    // REQUEST
    // ================================================================

    public class CorrecaoSoloRequest
    {
        public int AnaliseId { get; set; }

        public int ForrageiraId { get; set; }

        public double Prnt { get; set; }

        public double SuperficieCalagem { get; set; }

        public double IncorporacaoCalagem { get; set; }

        public double SuperficieGessagem { get; set; }

        public double IncorporacaoGessagem { get; set; }
    }
}