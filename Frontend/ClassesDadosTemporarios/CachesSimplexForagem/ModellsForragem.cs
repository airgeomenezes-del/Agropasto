namespace Agropasto.ClassesDadosTemporarios.CachesSimplexForagem
{
  
    public class TesteFormulacao
    {

        public SimplexEntrada Entrada { get; set; }
            = new();


        public List<Fertilizante>
            FertilizantesSelecionados
        { get; set; }
            = new();


        public FormulacaoResultado? Resultado
        { get; set; }

        public double Prnt { get; set; }
    }


    public class SimplexEntrada
    {

        public List<FertilizanteEntrada>
            Fertilizantes
        { get; set; }
            = new();


        public ExigenciaEntrada Exigencia
        { get; set; }
            = new();


        public double QuantidadeMaximaMistura
        { get; set; }

    }


    public class FertilizanteEntrada
    {

        public string Nome { get; set; }
            = "";


        public double Preco { get; set; }


        public double N { get; set; }


        public double P { get; set; }


        public double K { get; set; }


        public double S { get; set; }


        public double QuantidadeMinima
        { get; set; }


        public double QuantidadeMaxima
        { get; set; }

    }


    public class ExigenciaEntrada
    {

        public double NMin { get; set; }

        public double NMax { get; set; }

        public double PMin { get; set; }

        public double PMax { get; set; }

        public double KMin { get; set; }

        public double KMax { get; set; }

        public double SMin { get; set; }

        public double SMax { get; set; }

    }


    public class FormulacaoResultado
    {

        public string Status { get; set; }
            = "";


        public double CustoTotal { get; set; }


        public double QuantidadeTotal { get; set; }


        public double TotalN { get; set; }


        public double TotalP { get; set; }


        public double TotalK { get; set; }


        public double TotalS { get; set; }


        public List<FertilizanteResultado>
            Fertilizantes
        { get; set; }
            = new();

    }


    public class FertilizanteResultado
    {

        public string Nome { get; set; }
            = "";


        public double Quantidade { get; set; }

    }


    public class RecomendacaoAdubacaoRequest
    {

        public int AnaliseId { get; set; }

        public double Prnt { get; set; }

        public int ForrageiraId { get; set; }


        public string Sistema { get; set; }
            = "";

    }


    public class RecomendacaoAdubacaoResultado
    {
        public double Area { get; set; }

        public int AnaliseId { get; set; }


        public int ForrageiraId { get; set; }


        public string Cliente { get; set; }
            = "";


        public string Grupo { get; set; }
            = "";


        public string Forrageira { get; set; }
            = "";


        public string Exigencia { get; set; }
            = "";


        public string Sistema { get; set; }
            = "";


        public double Nitrogenio { get; set; }


        public double Fosforo { get; set; }


        public double Potassio { get; set; }


        public double Enxofre { get; set; }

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

        public double Prnt { get; set; }

        public double SaturacaoDesejada { get; set; }

        public int ForrageiraId { get; set; }

        public List<FertilizantePdfDto> Fertilizantes { get; set; }
            = new();
    }
}
