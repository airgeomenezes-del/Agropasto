
using Backend.Pagamentos.Services;
using Backend.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Backend.Pagamentos.Filtros
{
    public class ExigirAssinaturaFilter : IAsyncAuthorizationFilter
    {
        private readonly PagamentosSupabaseService _pagamentosService;

        public ExigirAssinaturaFilter(
            PagamentosSupabaseService pagamentosService)
        {
            _pagamentosService = pagamentosService;
        }

        public async Task OnAuthorizationAsync(
            AuthorizationFilterContext context)
        {
            var usuarioClaim =
                context.HttpContext.User.FindFirst("sub")?.Value ??
                context.HttpContext.User.FindFirst(
                    ClaimTypes.NameIdentifier)?.Value;

            if (!Guid.TryParse(usuarioClaim, out Guid usuarioId))
            {
                context.Result = new UnauthorizedObjectResult(new
                {
                    sucesso = false,
                    mensagem = "Usuário não identificado."
                });

                return;
            }

            try
            {
                var situacao =
                    await _pagamentosService.ConsultarSituacaoAssinaturaAsync(
                        usuarioId,
                        context.HttpContext.RequestAborted);

                if (situacao == null || !situacao.AcessoLiberado)
                {
                    context.Result = new ObjectResult(new
                    {
                        sucesso = false,
                        acessoLiberado = false,
                        status = situacao?.Status ?? "SEM_ASSINATURA",
                        mensagem = "Sua assinatura não está ativa. Regularize seu pagamento para continuar utilizando o Agropasto."
                    })
                    {
                        StatusCode = 403
                    };

                    return;
                }
            }
            catch
            {
                // Em caso de falha na consulta, o acesso é bloqueado.
                context.Result = new ObjectResult(new
                {
                    sucesso = false,
                    mensagem = "Não foi possível verificar sua assinatura. Tente novamente."
                })
                {
                    StatusCode = 503
                };
            }
        }
    }
}
