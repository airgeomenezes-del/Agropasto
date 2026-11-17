
using Agropasto.Caches;
using Backend.Controller;
using Backend.Controllerss;
using Backend.Services;
using Backend.Transferencias;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Backend.Controllers
{
    public class BuscarAnaliseSoloID
    {
        private readonly SupabaseService _supabase;

        public BuscarAnaliseSoloID(SupabaseService supabase)
        {
            _supabase = supabase;
        }

        public async Task<IActionResult> BuscarPorIdAsync(
        int id,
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

                var analise =
                    await _supabase.BuscarAnalise(
                        id,
                        usuarioId);

                if (analise == null)
                {
                    return new NotFoundObjectResult(new
                    {
                        sucesso = false,
                        mensagem =
                            "Análise não encontrada ou não pertence ao usuário."
                    });
                }

                return new OkObjectResult(analise);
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
