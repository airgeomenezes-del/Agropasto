
namespace Backend.Transferencias
{
    public class RelatorioAdubacaoAnualPdfRequest
    {
        public int AnaliseId { get; set; }
        public int CulturaAnualId { get; set; }

        public string Cultura { get; set; } = "";
        public double ProdutividadeTonHa { get; set; }
        public double AreaHa { get; set; }

        public bool PlantioDireto { get; set; }
        public bool Irrigado { get; set; }

        public double NitrogenioFundacao { get; set; }
        public double FosforoFundacao { get; set; }
        public double PotassioFundacao { get; set; }

        public double NitrogenioCobertura { get; set; }
        public double PotassioCobertura { get; set; }

        public List<FaseAdubacaoAnualPdfDto> Fases { get; set; } = new();
    }

    public class FaseAdubacaoAnualPdfDto
    {
        public string Tipo { get; set; } = "";
        public string Nome { get; set; } = "";
        public string Status { get; set; } = "";

        public double AreaHa { get; set; }
        public double QuantidadeKgHa { get; set; }
        public double QuantidadeKgArea { get; set; }

        public double NitrogenioKgHa { get; set; }
        public double FosforoKgHa { get; set; }
        public double PotassioKgHa { get; set; }
        public double EnxofreKgHa { get; set; }

        public double CustoPorHa { get; set; }
        public double CustoTotalArea { get; set; }

        public List<FertilizanteFasePdfDto> Fertilizantes { get; set; } = new();
    }

    public class FertilizanteFasePdfDto
    {
        public string Nome { get; set; } = "";

        public double QuantidadeKgHa { get; set; }
        public double QuantidadeKgArea { get; set; }

        // Quantidade calculada pela formulação para a planta padrão.
        public double QuantidadeGramasPlanta { get; set; }

        public double NitrogenioKgHa { get; set; }
        public double FosforoKgHa { get; set; }
        public double PotassioKgHa { get; set; }
        public double EnxofreKgHa { get; set; }

        public double CustoPorHa { get; set; }
        public double CustoTotalArea { get; set; }
    }
}
