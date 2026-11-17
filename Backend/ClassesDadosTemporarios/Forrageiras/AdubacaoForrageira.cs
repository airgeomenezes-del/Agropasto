namespace Backend.Transferencias
{


    public class RecomendacaoAdubacaoRequest
    {
        public int AnaliseId { get; set; }

        public int ForrageiraId { get; set; }

        public string Sistema { get; set; } = "";

        public double NecessidadeCalagem { get; set; }

        public double NecessidadeGessagem { get; set; }
        
        public double Prnt { get; set; }
    }


    public class RecomendacaoAdubacaoResultado
    {
        public int AnaliseId { get; set; }

        public int ForrageiraId { get; set; }

        public string Cliente { get; set; } = "";

        public string Grupo { get; set; } = "";

        public string Forrageira { get; set; } = "";

        public string Exigencia { get; set; } = "";

        public string Sistema { get; set; } = "";

        public double Nitrogenio { get; set; }

        public double Fosforo { get; set; }

        public double Potassio { get; set; }

        public double Enxofre { get; set; }
        public double NecessidadeCalagem { get; internal set; }
        public double NecessidadeGessagem { get; internal set; }
        public double Area { get; internal set; }
        public double Prnt { get; internal set; }
    }
}