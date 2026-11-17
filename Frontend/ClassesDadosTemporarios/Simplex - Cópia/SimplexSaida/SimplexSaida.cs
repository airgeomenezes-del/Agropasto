namespace Agropasto.Caches
{
   
        public class FormulacaoResultado
        {
            public string Status { get; set; } = "";

            public double CustoTotal { get; set; }

            public double QuantidadeTotal { get; set; }

            public double TotalN { get; set; }
            public double TotalP { get; set; }
            public double TotalK { get; set; }
            public double TotalS { get; set; }

            public List<FertilizanteResultado> Fertilizantes { get; set; } = new();
        }

        public class FertilizanteResultado
        {
            public string Nome { get; set; } = "";

            public double Quantidade { get; set; }

            public double N { get; set; }
            public double P { get; set; }
            public double K { get; set; }
            public double S { get; set; }

            public double Custo { get; set; }
        }
    }