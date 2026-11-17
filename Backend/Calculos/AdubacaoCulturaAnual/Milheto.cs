
namespace Backend.Services
{
    public class AdubacaoMilhetoFundacao
    {
        // Nitrogênio na semeadura (kg/ha)
        public double Nmilheto()
        {
            return 20;
        }

        // Fósforo (P2O5) na semeadura (kg/ha)
        public double Fmilheto(string exigencia, double tonelada)
        {
            if (tonelada == 2)
                return exigencia == "Alto" ? 30 : 60;

            return exigencia == "Alto" ? 40 : 80;
        }

        // Potássio (K2O) na semeadura (kg/ha)
        public double Kmilheto(string exigencia, double tonelada)
        {
            if (tonelada == 2)
                return exigencia == "Alto" ? 20 : 40;

            return exigencia == "Alto" ? 30 : 60;
        }
    }

    public class AdubacaoMilhetoCobertura
    {
        // Dose total de nitrogênio em cobertura (kg/ha)
        public double NCcoberturaMilheto(double tonelada)
        {
            if (tonelada == 2)
                return 40;

            return 60;
        }

        // Primeira aplicação: planta com 6 folhas.
        // Em solos com menos de 15% de argila, aplicar 50%.
        // Em solos com 15% ou mais de argila, aplicar a dose total.
        public double NPrimeiraCoberturaMilheto(
            double tonelada,
            double teorArgila)
        {
            double dose = NCcoberturaMilheto(tonelada);

            if (teorArgila < 15)
                return dose * 0.50;

            return dose;
        }

        // Segunda aplicação: planta com 10 folhas.
        // Aplicar 50% somente em solos com menos de 15% de argila.
        public double NSegundaCoberturaMilheto(
            double tonelada,
            double teorArgila)
        {
            if (teorArgila >= 15)
                return 0;

            double dose = NCcoberturaMilheto(tonelada);

            return dose * 0.50;
        }
    }
}
