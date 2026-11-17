using Agropasto.Caches;
using Backend.Controller;
using Backend.Controllerss;
using Backend.Services;
using Backend.Transferencias;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using static Backend.Services.SupabaseService;

namespace Backend.Controllers
{
    public class SalvarAnaliseSolo
    {
        private readonly SupabaseService _supabase;

        public SalvarAnaliseSolo(SupabaseService supabase)
        {
            _supabase = supabase;
        }

        // =====================================================
        // SALVAR ANÁLISE
        // =====================================================

        public async Task<IActionResult> ReceberAsync(
        AnaliseQuimica analise,
        ClaimsPrincipal user)
        {
            try
            {
                // ID DO USUÁRIO AUTENTICADO
                var usuarioId =
                    user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (string.IsNullOrWhiteSpace(usuarioId))
                {
                    return new UnauthorizedResult();
                }

                // NUNCA CONFIAR NO usuario_id DO FRONTEND
                analise.usuario_id = usuarioId;

                // SALVAR E PEGAR O ID GERADO
                var id = await _supabase.SalvarAnalise(analise);

                // RETORNAR ID PARA O FRONTEND
                return new OkObjectResult(new
                {
                    sucesso = true,
                    id = id,
                    mensagem = "Análise salva com sucesso!"
                });
            }
            catch (LimiteAnalisesException ex)
            {
                // LIMITE DE ANÁLISES ATINGIDO
                return new BadRequestObjectResult(new
                {
                    sucesso = false,
                    mensagem = ex.Message
                });
            }
            catch (Exception ex)
            {
                return new ObjectResult(new
                {
                    sucesso = false,
                    erro = ex.Message,
                    inner = ex.InnerException?.Message
                })
                {
                    StatusCode = StatusCodes.Status500InternalServerError
                };
            }
        }


        // =====================================================
        // BUSCAR ANÁLISES
        // =====================================================

        public async Task<IActionResult> BuscarAsync(
            ClaimsPrincipal user)
        {
            try
            {
                var usuarioId =
                    user.FindFirst(
                        ClaimTypes.NameIdentifier)?.Value;

                if (string.IsNullOrWhiteSpace(usuarioId))
                {
                    return new UnauthorizedResult();
                }

                var analises =
                    await _supabase.BuscarAnalises(usuarioId);

                return new OkObjectResult(analises);
            }
            catch (Exception ex)
            {
                return new ObjectResult(new
                {
                    sucesso = false,
                    erro = ex.Message,
                    inner = ex.InnerException?.Message
                })
                {
                    StatusCode =
                        StatusCodes.Status500InternalServerError
                };
            }
        }
    }
}