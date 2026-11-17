
using Agropasto.Caches;
using Backend.Controller;
using Backend.Controllerss;
using Backend.Services;
using Backend.Transferencias;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Backend.Controllerss
{
    public class EditarAnaliseSolo
    {
        private readonly SupabaseService _supabase;

        public EditarAnaliseSolo(SupabaseService supabase)
        {
            _supabase = supabase;
        }

        public async Task<IActionResult> EditarAsync(
            int id,
            AnaliseQuimica analise,
            ClaimsPrincipal user)
        {
            try
            {
                // Pega o ID do usuário autenticado pelo JWT
                var usuarioId =
                    user.FindFirst(
                        ClaimTypes.NameIdentifier)?.Value;

                if (string.IsNullOrWhiteSpace(usuarioId))
                {
                    return new UnauthorizedResult();
                }

                // Nunca confiar no usuario_id enviado pelo Front
                // O usuário vem do JWT
                analise.usuario_id = usuarioId;

                // Edita somente a análise pertencente
                // ao usuário autenticado
                await _supabase.EditarAnalise(
                    id,
                    usuarioId,
                    analise);

                return new OkObjectResult(new
                {
                    sucesso = true,
                    mensagem = "Análise editada com sucesso!"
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
