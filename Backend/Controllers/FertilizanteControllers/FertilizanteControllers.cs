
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
    [Route("api/fertilizantes")]   
    public class FertilizantesController : ControllerBase
    {
        private readonly TrazerFertilizantes _fertilizantes;

        public FertilizantesController(
            TrazerFertilizantes fertilizantes)
        {
            _fertilizantes = fertilizantes;
        }


        // =========================================================
        // BUSCAR FERTILIZANTES
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> BuscarFertilizantes()
        {
            try
            {
                var usuarioId = ObterUsuarioId();

                if (usuarioId == null)
                    return Unauthorized();


                var fertilizantes =
                    await _fertilizantes.BuscarFertilizantes(
                        usuarioId.Value);


                return Ok(fertilizantes);
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    erro = ex.Message
                });
            }
        }


        // =========================================================
        // INSERIR FERTILIZANTE
        // =========================================================

        [HttpPost]
        public async Task<IActionResult> InserirFertilizante(
            [FromBody] NovoFertilizante fertilizante)
        {
            try
            {
                var usuarioId = ObterUsuarioId();

                if (usuarioId == null)
                    return Unauthorized();


                if (fertilizante == null)
                {
                    return BadRequest(new
                    {
                        erro = "Dados do fertilizante não informados."
                    });
                }


                if (string.IsNullOrWhiteSpace(
                    fertilizante.produto))
                {
                    return BadRequest(new
                    {
                        erro = "Informe o nome do fertilizante."
                    });
                }


                if (fertilizante.preco_kg < 0)
                {
                    return BadRequest(new
                    {
                        erro = "O preço não pode ser negativo."
                    });
                }


                if (fertilizante.Nitrogenio < 0 ||
                    fertilizante.Fósforo < 0 ||
                    fertilizante.Potássio < 0 ||
                    fertilizante.Exofre < 0)
                {
                    return BadRequest(new
                    {
                        erro = "Os teores dos nutrientes não podem ser negativos."
                    });
                }


                var id =
                    await _fertilizantes.InserirFertilizante(
                        usuarioId.Value,
                        fertilizante);


                return Ok(new
                {
                    sucesso = true,
                    id = id
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    erro = ex.Message
                });
            }
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> ExcluirFertilizante(int id)
        {
            try
            {
                var usuarioId = ObterUsuarioId();

                if (usuarioId == null)
                    return Unauthorized();

                var excluido =
                    await _fertilizantes.ExcluirFertilizante(
                        usuarioId.Value,
                        id);

                if (!excluido)
                {
                    return NotFound(new
                    {
                        erro = "Fertilizante não encontrado ou não pertence ao usuário."
                    });
                }

                return Ok(new
                {
                    sucesso = true,
                    mensagem = "Fertilizante excluído com sucesso."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    erro = ex.Message
                });
            }
        }

        // =========================================================
        // TESTAR CONEXÃO
        // =========================================================

        [HttpGet("teste-conexao")]
        [AllowAnonymous]
        public async Task<IActionResult> TestarConexao()
        {
            var conectado =
                await _fertilizantes.TestarConexao();


            if (conectado)
            {
                return Ok(new
                {
                    sucesso = true,
                    mensagem =
                        "Conexão com o Supabase realizada com sucesso."
                });
            }


            return BadRequest(new
            {
                sucesso = false,
                mensagem =
                    "Não foi possível conectar ao Supabase."
            });
        }


        // =========================================================
        // USUÁRIO DO JWT
        // =========================================================

        private Guid? ObterUsuarioId()
        {
            var claim =
                User.FindFirst(
                    ClaimTypes.NameIdentifier);


            if (claim == null)
                return null;


            if (Guid.TryParse(
                claim.Value,
                out var usuarioId))
            {
                return usuarioId;
            }


            return null;
        }
    }
}
