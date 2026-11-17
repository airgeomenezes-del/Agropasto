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
    public class ExcluirAnaliseSolo
    {
        private readonly SupabaseService _supabase;

        public ExcluirAnaliseSolo(SupabaseService supabase)
        {
            _supabase = supabase;
        }

        public async Task<IActionResult> ExcluirAsync(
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

                await _supabase.ExcluirAnalise(
                    id,
                    usuarioId);

                return new OkObjectResult(new
                {
                    sucesso = true,
                    mensagem = "Análise excluída com sucesso!"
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
                    StatusCode =
                        StatusCodes.Status500InternalServerError
                };
            }
        }
    }

}
