using Npgsql;

namespace Agropasto.Caches
{
    public class CorrecaoSolo
    {
        public int id { get; set; }

        public string usuario_id { get; set; } = "";

        public int analise_id { get; set; }

        public string cliente { get; set; } = "";

        public string grupo { get; set; } = "";

        public string forrageira { get; set; } = "";

        public string exigencia { get; set; } = "";

        public double saturacao_desejada { get; set; }

        public double prnt { get; set; }

        public double superficie_calagem { get; set; }

        public double incorporacao_calagem { get; set; }

        public double superficie_gessagem { get; set; }

        public double incorporacao_gessagem { get; set; }

        public double necessidade_calagem { get; set; }

        public double necessidade_gessagem { get; set; }

        public DateTime data_criacao { get; set; }

        public double necessidade_calagem_total { get; set; }

        public double necessidade_gessagem_total { get; set; }
    }



    
}