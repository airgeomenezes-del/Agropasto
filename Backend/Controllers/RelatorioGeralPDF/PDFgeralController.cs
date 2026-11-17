using Backend.Pagamentos.Filtros;
using Backend.Services;
using Backend.Transferencias;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Backend.Pagamentos.Filtros;

namespace Backend.Controllers
{
    [Authorize]
    [ExigirAssinatura]
    [ApiController]
    [Route("api/relatorio-simplex-geral")]    
    public class RelatorioSimplexGeralController : ControllerBase
    {
        private readonly RelatorioSimplexGeralPdfService _pdfService;
        private readonly ILogger<RelatorioSimplexGeralController> _logger;

        public RelatorioSimplexGeralController(
            RelatorioSimplexGeralPdfService pdfService,
            ILogger<RelatorioSimplexGeralController> logger)
        {
            _pdfService = pdfService;
            _logger = logger;
        }

        [HttpPost("pdf")]
        [Produces("application/pdf")]
        public IActionResult GerarPdf(
            [FromBody] RelatorioSimplexGeralPdfRequest request)
        {
            if (request?.Formulacoes == null ||
                request.Formulacoes.Count == 0)
            {
                return BadRequest(
                    "Informe ao menos uma formulação para gerar o PDF.");
            }

            try
            {
                byte[] arquivo = _pdfService.GerarPdf(request);

                if (arquivo == null || arquivo.Length == 0)
                {
                    throw new Exception("O serviço gerou um PDF vazio.");
                }

                string nomeArquivo =
                    $"Relatorio_Simplex_Geral_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";

                return File(
                    arquivo,
                    "application/pdf",
                    nomeArquivo);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Erro ao gerar o relatório Simplex Geral.");

                return Problem(
                    title: "Erro ao gerar o relatório",
                    detail: ex.Message,
                    statusCode: StatusCodes.Status500InternalServerError);
            }
        }
    }
}