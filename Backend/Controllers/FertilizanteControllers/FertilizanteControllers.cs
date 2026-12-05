
using Backend.Pagamentos.Filtros;
using Backend.Services;
using Backend.Transferencias;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/fertilizantes")]
    [Authorize]
    [ExigirAssinatura]
    public class FertilizantesController : ControllerBase
    {
        private readonly TrazerFertilizantes _fertilizantes;

        public FertilizantesController(
            TrazerFertilizantes fertilizantes)
        {
            _fertilizantes = fertilizantes;
        }

        // =========================================================
        // OBTER ID DO USUÁRIO AUTENTICADO
        // =========================================================

        private Guid? ObterUsuarioId()
        {
            var identificador = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (Guid.TryParse(identificador, out var usuarioId))
                return usuarioId;

            return null;
        }

        // =========================================================
        // VALIDAR DADOS DO FERTILIZANTE
        // =========================================================

        private static bool ValidarFertilizante(
            NovoFertilizante fertilizante)
        {
            if (fertilizante == null)
                return false;

            if (string.IsNullOrWhiteSpace(fertilizante.produto))
                return false;

            if (!double.IsFinite(fertilizante.preco_kg) ||
                fertilizante.preco_kg < 0)
                return false;

            if (!double.IsFinite(fertilizante.Nitrogenio) ||
                fertilizante.Nitrogenio < 0)
                return false;

            if (!double.IsFinite(fertilizante.Fósforo) ||
                fertilizante.Fósforo < 0)
                return false;

            if (!double.IsFinite(fertilizante.Potássio) ||
                fertilizante.Potássio < 0)
                return false;

            if (!double.IsFinite(fertilizante.Exofre) ||
                fertilizante.Exofre < 0)
                return false;

            return true;
        }

        // =========================================================
        // LISTAR FERTILIZANTES
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> BuscarFertilizantes()
        {
            var usuarioId = ObterUsuarioId();

            if (usuarioId == null)
                return Unauthorized();

            var lista =
                await _fertilizantes.BuscarFertilizantes(
                    usuarioId.Value);

            return Ok(lista);
        }

        // =========================================================
        // CADASTRAR FERTILIZANTE DO USUÁRIO
        // =========================================================

        [HttpPost]
        public async Task<IActionResult> InserirFertilizante(
            [FromBody] NovoFertilizante fertilizante)
        {
            var usuarioId = ObterUsuarioId();

            if (usuarioId == null)
                return Unauthorized();

            if (!ValidarFertilizante(fertilizante))
            {
                return BadRequest(
                    "Verifique o nome, preço e teores dos nutrientes.");
            }

            var id =
                await _fertilizantes.InserirFertilizante(
                    usuarioId.Value,
                    fertilizante);

            return Ok(new
            {
                mensagem = "Fertilizante cadastrado com sucesso.",
                id
            });
        }

        // =========================================================
        // EDITAR FERTILIZANTE DO USUÁRIO
        // PUT: api/fertilizantes/10
        // =========================================================

        [HttpPut("{id:int}")]
        public async Task<IActionResult> AtualizarFertilizante(
            int id,
            [FromBody] NovoFertilizante fertilizante)
        {
            var usuarioId = ObterUsuarioId();

            if (usuarioId == null)
                return Unauthorized();

            if (id <= 0)
                return BadRequest("ID do fertilizante inválido.");

            if (!ValidarFertilizante(fertilizante))
            {
                return BadRequest(
                    "Verifique o nome, preço e teores dos nutrientes.");
            }

            var atualizado =
                await _fertilizantes.AtualizarFertilizanteUsuario(
                    usuarioId.Value,
                    id,
                    fertilizante);

            if (!atualizado)
            {
                return NotFound(
                    "Fertilizante não encontrado ou não pertence ao usuário.");
            }

            return Ok(new
            {
                mensagem = "Fertilizante atualizado com sucesso."
            });
        }

        // =========================================================
        // EXCLUIR FERTILIZANTE DO USUÁRIO
        // DELETE: api/fertilizantes/10
        // =========================================================

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> ExcluirFertilizante(int id)
        {
            var usuarioId = ObterUsuarioId();

            if (usuarioId == null)
                return Unauthorized();

            if (id <= 0)
                return BadRequest("ID do fertilizante inválido.");

            var excluido =
                await _fertilizantes.ExcluirFertilizante(
                    usuarioId.Value,
                    id);

            if (!excluido)
            {
                return NotFound(
                    "Fertilizante não encontrado ou não pertence ao usuário.");
            }

            return Ok(new
            {
                mensagem = "Fertilizante excluído com sucesso."
            });
        }

        // =========================================================
        // ALTERAR PREÇO DE FERTILIZANTE DO SISTEMA
        // PUT: api/fertilizantes/10/preco
        // =========================================================

        [HttpPut("{id:int}/preco")]
        public async Task<IActionResult> AlterarPreco(
            int id,
            [FromBody] AlterarPrecoRequest request)
        {
            var usuarioId = ObterUsuarioId();

            if (usuarioId == null)
                return Unauthorized();

            if (id <= 0)
                return BadRequest("ID do fertilizante inválido.");

            if (request == null ||
                !double.IsFinite(request.preco_kg) ||
                request.preco_kg < 0)
            {
                return BadRequest("Informe um preço válido.");
            }

            var existe =
                await _fertilizantes.ExisteFertilizanteSistema(id);

            if (!existe)
            {
                return NotFound(
                    "Fertilizante padrão do sistema não encontrado.");
            }

            await _fertilizantes.SalvarPrecoPersonalizado(
                usuarioId.Value,
                id,
                request.preco_kg);

            return Ok(new
            {
                mensagem = "Preço personalizado salvo com sucesso.",
                preco_kg = request.preco_kg
            });
        }

        // =========================================================
        // RESTAURAR PREÇO ORIGINAL
        // DELETE: api/fertilizantes/10/preco
        // =========================================================

        [HttpDelete("{id:int}/preco")]
        public async Task<IActionResult> RestaurarPrecoOriginal(int id)
        {
            var usuarioId = ObterUsuarioId();

            if (usuarioId == null)
                return Unauthorized();

            if (id <= 0)
                return BadRequest("ID do fertilizante inválido.");

            var existe =
                await _fertilizantes.ExisteFertilizanteSistema(id);

            if (!existe)
            {
                return NotFound(
                    "Fertilizante padrão do sistema não encontrado.");
            }

            var restaurado =
                await _fertilizantes.RestaurarPrecoOriginal(
                    usuarioId.Value,
                    id);

            if (!restaurado)
            {
                return NotFound(
                    "Esse fertilizante já está utilizando o preço original.");
            }

            return Ok(new
            {
                mensagem = "Preço original restaurado com sucesso."
            });
        }

        // =========================================================
        // TESTAR CONEXÃO
        // =========================================================

        [AllowAnonymous]
        [HttpGet("teste-conexao")]
        public async Task<IActionResult> TestarConexao()
        {
            var conectado =
                await _fertilizantes.TestarConexao();

            if (!conectado)
            {
                return StatusCode(
                    500,
                    "Não foi possível conectar ao banco de dados.");
            }

            return Ok("Conexão com o banco realizada com sucesso.");
        }
    }

    // =============================================================
    // DTO PARA ALTERAÇÃO DE PREÇO
    // =============================================================

    public class AlterarPrecoRequest
    {
        public double preco_kg { get; set; }
    }
}
