using Agropasto.Caches;
using Backend.Services;
using Backend.Transferencias;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Backend.Controllers
{
   
    public class CorrecaoSoloController : BaseControllerCorrecao
    {
        private readonly CorrecaoSoloService _correcaoSoloService;
        private readonly SupabaseService _supabase;
        private readonly ForrageirasSupabase _forrageiras;
        private readonly BuscarAnaliseSolo _BuscarAnaliseSolo;
        private readonly BuscarForrageira _BuscarForrageira;
        private readonly CalcularCorrecao _CalcularCorrecao;

        public CorrecaoSoloController(
            CorrecaoSoloService correcaoSoloService,
            SupabaseService supabase,
            ForrageirasSupabase forrageiras,
            BuscarAnaliseSolo BuscarAnaliseSolo,
            BuscarForrageira buscarForrageira,
            CalcularCorrecao calcularCorrecao)
        {
            _correcaoSoloService = correcaoSoloService;
            _supabase = supabase;
            _forrageiras = forrageiras;
            _BuscarAnaliseSolo = BuscarAnaliseSolo;
            _BuscarForrageira = buscarForrageira;
            _CalcularCorrecao = calcularCorrecao;
        }





        // ============================================================
        // BUSCAR ANÁLISES DO USUÁRIO
        // GET: api/correcao-solo/analises
        // ============================================================

        [HttpGet("analises")]        
        public async Task<IActionResult> Buscar()
        {
            var resultado = await _BuscarAnaliseSolo.BuscarAsync(User);

            return Ok(resultado);
        }



        // ============================================================
        // BUSCAR FORRAGEIRAS
        // GET: api/correcao-solo/forrageiras
        // ============================================================

        [HttpGet("forrageiras")]
        public async Task<IActionResult> BuscarForrageiras()
        {
            return await _BuscarForrageira.BuscarForrageirasAsync();
        }


        // ============================================================
        // CALCULAR CORREÇÃO DO SOLO
        // POST: api/correcao-solo/calcular
        // ============================================================

       
        [Authorize]
        [HttpPost("calcular")]
        public async Task<IActionResult> Calcular(
        [FromBody] CorrecaoSoloRequest request)
        {
            return await _CalcularCorrecao.CalcularAsync(
                request,
                User);
        }
    }

        
}