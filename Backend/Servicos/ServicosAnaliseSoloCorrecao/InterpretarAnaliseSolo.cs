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
    public class InterpretarAnaliseSolo
    {
        private readonly SupabaseService _supabase;

        public InterpretarAnaliseSolo(SupabaseService supabase)
        {
            _supabase = supabase;
        }

        public async Task<IActionResult> InterpretarAsync(
    int id,
    ClaimsPrincipal user)
        {
            Console.WriteLine(
                "========================================");

            Console.WriteLine(
                "[SERVICE] ENTROU NO MÉTODO INTERPRETAR");

            Console.WriteLine(
                $"[SERVICE] ID RECEBIDO: {id}");

            try
            {
                // ---------------------------------------------
                // PEGAR USUÁRIO DO JWT
                // ---------------------------------------------

                var usuarioId =
                    user.FindFirst(
                        ClaimTypes.NameIdentifier)?.Value;

                Console.WriteLine(
                    $"[SERVICE] USUARIO ID: {usuarioId}");

                if (string.IsNullOrWhiteSpace(usuarioId))
                {
                    Console.WriteLine(
                        "[SERVICE] USUARIO ID NÃO ENCONTRADO.");

                    return new UnauthorizedResult();
                }

                // ---------------------------------------------
                // CHAMAR SUPABASE
                // ---------------------------------------------

                Console.WriteLine(
                    "[SERVICE] Chamando SupabaseService.InterpretarAnalise...");

                var resultado =
                    await _supabase.InterpretarAnalise(
                        id,
                        usuarioId);

                Console.WriteLine(
                    "[SERVICE] SupabaseService retornou.");

                // ---------------------------------------------
                // RESULTADO NULL
                // ---------------------------------------------

                if (resultado == null)
                {
                    Console.WriteLine(
                        "[SERVICE] RESULTADO NULL.");

                    return new NotFoundObjectResult(new
                    {
                        sucesso = false,
                        mensagem =
                            $"A análise com ID {id} não foi encontrada ou não pertence ao usuário."
                    });
                }

                // ---------------------------------------------
                // SUCESSO
                // ---------------------------------------------

                Console.WriteLine(
                    "[SERVICE] INTERPRETAÇÃO CONCLUÍDA COM SUCESSO.");

                Console.WriteLine(
                    "========================================");

                return new OkObjectResult(resultado);
            }
            catch (Exception ex)
            {
                // ---------------------------------------------
                // ERRO
                // ---------------------------------------------

                Console.WriteLine(
                    "========================================");

                Console.WriteLine(
                    "[SERVICE] ERRO AO INTERPRETAR");

                Console.WriteLine(
                    $"[SERVICE] TIPO: {ex.GetType().FullName}");

                Console.WriteLine(
                    $"[SERVICE] MENSAGEM: {ex.Message}");

                Console.WriteLine(
                    $"[SERVICE] INNER: {ex.InnerException?.Message}");

                Console.WriteLine(
                    "[SERVICE] STACK:");

                Console.WriteLine(
                    ex.StackTrace);

                Console.WriteLine(
                    "========================================");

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
