namespace Agropasto.Caches
{
    public class SimplexEntrada
    {

        public List<FertilizanteEntrada> Fertilizantes { get; set; } = new();

        public ExigenciaEntrada Exigencia { get; set; } = new();

        // Quantidade máxima total da mistura em kg/ha
        public double QuantidadeMaximaMistura { get; set; }
    }

    public class FertilizanteEntrada
    {
        public string Nome { get; set; } = "";

        // Preço por kg
        public double Preco { get; set; }

        // Composição
        public double N { get; set; }
        public double P { get; set; }
        public double K { get; set; }
        public double S { get; set; }

        // Limites de utilização do fertilizante
        public double QuantidadeMinima { get; set; }
        public double QuantidadeMaxima { get; set; }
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
}