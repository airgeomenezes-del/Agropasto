using Agropasto.Caches;
using Backend.Controller;
using Backend.Controllerss;
using Backend.Services;
using Backend.Transferencias;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Backend.Controller
{
    public class InterpretacaoAnaliseSoloGET
    {
        private readonly SupabaseService _supabase;

        public InterpretacaoAnaliseSoloGET(SupabaseService supabase)
        {
            _supabase = supabase;
        }

        public async Task<IActionResult> InterpretarGetAsync(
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

                var resultado =
                    await _supabase.InterpretarAnalise(
                        id,
                        usuarioId);

                if (resultado == null)
                {
                    return new NotFoundObjectResult(new
                    {
                        sucesso = false,
                        mensagem =
                            $"A análise com ID {id} não foi encontrada ou não pertence ao usuário."
                    });
                }

                return new OkObjectResult(resultado);
            }
            catch (Exception ex)
            {
                return new ObjectResult(new
                {
                    sucesso = false,
                    erro = ex.Message,
                    inner = ex.InnerException?.Message,
                    stack = ex.StackTrace
                })
                {
                    StatusCode =
                        StatusCodes.Status500InternalServerError
                };
            }
        }
    }
}
