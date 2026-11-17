using Backend.Services;
using Backend.Transferencias;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers
{
    public class BuscarForrageira
    {
       
        private readonly ForrageirasSupabase _forrageiras;

                        
        public BuscarForrageira(
            ForrageirasSupabase forrageiras)
        {
            _forrageiras = forrageiras;
        }

        public async Task<IActionResult> BuscarForrageirasAsync()
        {
            try
            {
                var forrageiras =
                    await _forrageiras.BuscarForrageiras();

                return new OkObjectResult(forrageiras);
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    "========================================");

                Console.WriteLine(
                    "ERRO AO BUSCAR FORRAGEIRAS");

                Console.WriteLine(ex.ToString());

                Console.WriteLine(
                    "========================================");

                return new ObjectResult(new
                {
                    sucesso = false,
                    erro = ex.Message,
                    detalhe = ex.ToString()
                })
                {
                    StatusCode = 500
                };
            }
        }
    }
}
