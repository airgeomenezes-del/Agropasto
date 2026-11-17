using Agropasto.Caches;

namespace Backend.Services
{
    public class FormularFaseAnualRequest
    {
        public int AnaliseId { get; set; }

        public int CulturaAnualId { get; set; }

        public SimplexEntrada Entrada { get; set; } = new();

        public double PopulacaoPadraoHa { get; set; } =
            10000.0 / (0.23 * 0.60);

        public double PopulacaoAtualHa { get; set; } =
            10000.0 / (0.23 * 0.60);

        public double PopulacaoPadraoFeijaoHa =>
        10000.0 / (1.0 * 0.6);
    }
}