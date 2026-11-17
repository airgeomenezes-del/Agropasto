
using System;

namespace Backend.Pagamentos.DTOs
{
    public class PagamentoPixResponse
    {
        public Guid AssinaturaId { get; set; }

        public Guid PagamentoId { get; set; }

        public string Plano { get; set; } = "";

        public decimal Valor { get; set; }

        public string Status { get; set; } = "";

        public string CodigoCopiaECola { get; set; } = "";

        public string ImagemBase64 { get; set; } = "";

        public string? DataExpiracao { get; set; }

        public DateOnly DataVencimento { get; set; }
    }
}
