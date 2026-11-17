
namespace Backend.Controllers
{
    public class CorrecaoSoloRequest
    {
        public double SaturacaoDesejada { get; set; }

        public int AnaliseId { get; set; }

        public int ForrageiraId { get; set; }

        public int CulturaAnualId { get; set; }

        public double Prnt { get; set; }

        public double SuperficieCalagem { get; set; }

        public double IncorporacaoCalagem { get; set; }

        public double SuperficieGessagem { get; set; }

        public double IncorporacaoGessagem { get; set; }
    }
}
