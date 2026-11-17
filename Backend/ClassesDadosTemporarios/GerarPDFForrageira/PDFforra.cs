
namespace Agropasto.Caches
{
    public class RecomendacaoAdubacaoPdf
    {
        public int analise_id { get; set; }

        public string usuario_id { get; set; } = "";

        public int forrageira_id { get; set; }

        public string cliente { get; set; } = "";
        public string grupo { get; set; } = "";
        public string forrageira { get; set; } = "";
        public string exigencia { get; set; } = "";
        public string sistema { get; set; } = "";

        public double area { get; set; }

        // ==========================================
        // VALORES INFORMADOS PELO USUÁRIO
        // ==========================================

        public double saturacao_desejada { get; set; }

        public double prnt { get; set; }

        // ==========================================
        // VALORES DA RECOMENDAÇÃO
        // ==========================================

        public double necessidade_calagem { get; set; }

        public double necessidade_gessagem { get; set; }

        public double nitrogenio { get; set; }

        public double fosforo { get; set; }

        public double potassio { get; set; }

        public double enxofre { get; set; }
    }


    public class FertilizantePdfDto
    {
        public string Nome { get; set; } = "";

        public double Quantidade { get; set; }

        public double Preco { get; set; }

        public double Custo { get; set; }
    }


    public class RelatorioPdfRequest
    {
        public int AnaliseId { get; set; }

        public int ForrageiraId { get; set; }

        public double Prnt { get; set; }

        public double SaturacaoDesejada { get; set; }

        public List<FertilizantePdfDto> Fertilizantes { get; set; } = new();
    }
}
