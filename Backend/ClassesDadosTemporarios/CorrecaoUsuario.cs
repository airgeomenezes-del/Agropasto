namespace Backend.Transferencias
{

    //Recebe os dados para calcular a correção do solo do usuario
    public class CalculoCorrecaoRequest
    {
        public int AnaliseId { get; set; }

        public string Grupo { get; set; } = "";

        public string Forrageira { get; set; } = "";

        public double Prnt { get; set; }

        public double SuperficieCalagem { get; set; }

        public double IncorporacaoCalagem { get; set; }

        public double SuperficieGessagem { get; set; }

        public double IncorporacaoGessagem { get; set; }
    }
}