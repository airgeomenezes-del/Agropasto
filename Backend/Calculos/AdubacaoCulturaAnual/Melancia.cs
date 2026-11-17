
namespace Backend.Services
{
    // =====================================================
    // MODELO DE RETORNO DAS FASES
    // =====================================================

    public class FaseAdubacaoMelancia
    {
        public string Fase { get; set; } = string.Empty;

        public string Momento { get; set; } = string.Empty;

        public double N { get; set; }

        public double P2O5 { get; set; }

        public double K2O { get; set; }
    }

    // =====================================================
    // RESULTADO COMPLETO DA ADUBAÇÃO
    // =====================================================

    public class ResultadoAdubacaoMelancia
    {
        public FaseAdubacaoMelancia Fundacao { get; set; } = new();

        public FaseAdubacaoMelancia PrimeiraCobertura { get; set; } = new();

        public FaseAdubacaoMelancia SegundaCobertura { get; set; } = new();
    }

    // =====================================================
    // CÁLCULO DA ADUBAÇÃO DA MELANCIA
    // =====================================================

    public class AdubacaoMelanciaFundacao
    {
        // -------------------------------------------------
        // NITROGÊNIO TOTAL (kg/ha)
        // -------------------------------------------------

        public double NMelancia(string exigencia, double tonelada)
        {
            return 70;
        }

        // -------------------------------------------------
        // FÓSFORO P2O5 (kg/ha)
        // P em mg/dm³
        // -------------------------------------------------

        public double FMelancia(double fosforo)
        {
            if (fosforo <= 5)
                return 120;

            if (fosforo <= 10)
                return 90;

            if (fosforo <= 20)
                return 60;

            if (fosforo <= 40)
                return 30;

            return 0;
        }

        // -------------------------------------------------
        // POTÁSSIO K2O (kg/ha)
        // K em cmolc/dm³
        // -------------------------------------------------

        public double KMelancia(double potassio)
        {
            if (potassio <= 0.07)
                return 120;

            if (potassio <= 0.15)
                return 90;

            if (potassio <= 0.23)
                return 60;

            if (potassio <= 0.30)
                return 30;

            return 0;
        }

        // -------------------------------------------------
        // DISTRIBUIÇÃO EM TRÊS FASES
        // -------------------------------------------------

        public ResultadoAdubacaoMelancia Calcular(
            double fosforo,
            double potassio,
            string exigencia,
            double tonelada)
        {
            // Doses totais
            double nTotal = NMelancia(exigencia, tonelada);

            double pTotal = FMelancia(fosforo);

            double kTotal = KMelancia(potassio);

            // Um terço de N e K
            double nFase = nTotal / 3.0;

            double kFase = kTotal / 3.0;

            return new ResultadoAdubacaoMelancia
            {
                // =========================================
                // FASE 1 - FUNDAÇÃO
                // =========================================

                Fundacao = new FaseAdubacaoMelancia
                {
                    Fase = "Fundação",

                    Momento = "No plantio",

                    N = nFase,

                    P2O5 = pTotal,

                    K2O = kFase
                },

                // =========================================
                // FASE 2 - PRIMEIRA COBERTURA
                // =========================================

                PrimeiraCobertura = new FaseAdubacaoMelancia
                {
                    Fase = "Primeira cobertura",

                    Momento = "25 dias após o plantio",

                    N = nFase,

                    P2O5 = 0,

                    K2O = kFase
                },

                // =========================================
                // FASE 3 - SEGUNDA COBERTURA
                // =========================================

                SegundaCobertura = new FaseAdubacaoMelancia
                {
                    Fase = "Segunda cobertura",

                    Momento = "40 dias após o plantio",

                    N = nFase,

                    P2O5 = 0,

                    K2O = kFase
                }
            };
        }
    }
}
