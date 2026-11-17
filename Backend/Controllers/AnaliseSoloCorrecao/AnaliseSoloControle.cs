using Agropasto.Caches;
using Backend.Controller;
using Backend.Controllerss;
using Backend.Services;
using Backend.Transferencias;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using static Backend.Services.SupabaseService;
using Backend.Pagamentos.Filtros;

namespace Backend.Controllers
{
    
    public class AnaliseSoloController : BaseController
    {
        private readonly SupabaseService _supabase;
        private readonly BuscarAnaliseSolo _BuscarAnaliseSolo;
        private readonly SalvarAnaliseSolo _SalvarAnaliseSolo;
        private readonly EditarAnaliseSolo _EditarAnaliseSolo;
        private readonly ExcluirAnaliseSolo _ExcluirAnaliseSolo;
        private readonly BuscarAnaliseSoloID _BuscarAnaliseSoloID;
        private readonly InterpretarAnaliseSolo _InterpretarAnaliseSolo;
        private readonly InterpretacaoAnaliseSoloGET _InterpretacaoAnaliseSoloGET;

        public AnaliseSoloController(
            SupabaseService supabase,
            BuscarAnaliseSolo buscarAnaliseSolo,
            SalvarAnaliseSolo salvarAnaliseSolo,
            EditarAnaliseSolo editarAnaliseSolo,
            ExcluirAnaliseSolo excluirAnaliseSolo,
            BuscarAnaliseSoloID buscarAnaliseSoloID,
            InterpretarAnaliseSolo interpretarAnaliseSolo,
            InterpretacaoAnaliseSoloGET interpretacaoAnaliseSoloGET)
        {
            _supabase = supabase;
            _BuscarAnaliseSolo = buscarAnaliseSolo;
            _SalvarAnaliseSolo = salvarAnaliseSolo;
            _EditarAnaliseSolo = editarAnaliseSolo;
            _ExcluirAnaliseSolo = excluirAnaliseSolo;
            _BuscarAnaliseSoloID = buscarAnaliseSoloID;
            _InterpretarAnaliseSolo = interpretarAnaliseSolo;
            _InterpretacaoAnaliseSoloGET = interpretacaoAnaliseSoloGET;
        }


        // =========================================================
        // SALVAR ANÁLISE
        // =========================================================

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Receber(
        [FromBody] AnaliseQuimica analise)
        {
            try
            {
                return await _SalvarAnaliseSolo.ReceberAsync(
                    analise,
                    User);
            }
            catch (LimiteAnalisesException ex)
            {
                return BadRequest(new
                {
                    mensagem = ex.Message
                });
            }
        }


        // =========================================================
        // BUSCAR ANÁLISES DO USUÁRIO
        // =========================================================

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> BuscarAnalise()
        {
            var resultado = await _BuscarAnaliseSolo.BuscarAsync(User);

            return Ok(resultado);
        }



        // =========================================================
        // EDITAR ANÁLISE
        // =========================================================

        [Authorize]
        [HttpPut("{id}")]
        public async Task<IActionResult> Editar(
        int id,
        [FromBody] AnaliseQuimica analise)
        {
            return await _EditarAnaliseSolo.EditarAsync(
                id,
                analise,
                User);
        }


        // =========================================================
        // EXCLUIR ANÁLISE
        // =========================================================

        [Authorize]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Excluir(int id)
        {
            return await _ExcluirAnaliseSolo.ExcluirAsync(
                id,
                User);
        }


        // =========================================================
        // BUSCAR ANÁLISE POR ID
        // =========================================================

        [Authorize]
        [HttpGet("{id}")]
        public async Task<IActionResult> BuscarPorId(int id)
        {
            return await _BuscarAnaliseSoloID.BuscarPorIdAsync(
                id,
                User);
        }


        // =========================================================
        // INTERPRETAR ANÁLISE
        // =========================================================

        [Authorize]
        [HttpPost("interpretar/{id}")]
        public async Task<IActionResult> Interpretar(int id)
        {
            return await _InterpretarAnaliseSolo.InterpretarAsync(
                id,
                User);
        }


        // =========================================================
        // BUSCAR/INTERPRETAR VIA GET
        // =========================================================

        [Authorize]
        [HttpGet("interpretar/{id}")]
        public async Task<IActionResult> InterpretarGet(int id)
        {
            return await _InterpretacaoAnaliseSoloGET.InterpretarGetAsync(
                id,
                User);
        }
    }
}