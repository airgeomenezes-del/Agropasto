
using System.ComponentModel.DataAnnotations;

namespace Backend.Pagamentos.DTOs
{    

    public class CriarPagamentoPixRequest
    {
        public string Nome { get; set; } = "";
        public string CpfCnpj { get; set; } = "";

        public bool Recuperar { get; set; } = false;
    }
}
