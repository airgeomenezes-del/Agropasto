
namespace Backend.Services
{
    public class AdubacaoSorgoFundacao
    {
        // Nitrogênio na semeadura (kg/ha)
        public double Nsorgo()
        {
            return 20;
        }

        // Fósforo (P2O5) na semeadura (kg/ha)
        public double Fsorgo(string exigencia, double tonelada)
        {
            if (tonelada == 4)
                return exigencia == "Alto" ? 30 : 60;

            if (tonelada == 5)
                return exigencia == "Alto" ? 35 : 70;

            return exigencia == "Alto" ? 40 : 80;
        }

        // Potássio (K2O) na semeadura (kg/ha)
        public double Ksorgo(string exigencia, double tonelada)
        {
            if (tonelada == 4)
                return exigencia == "Alto" ? 20 : 40;

            if (tonelada == 5)
                return exigencia == "Alto" ? 25 : 50;

            return exigencia == "Alto" ? 30 : 60;
        }
    }

    public class AdubacaoSorgoCobertura
    {
        // Dose total de nitrogênio em cobertura (kg/ha)
        public double NCcoberturaSorgo(double tonelada)
        {
            if (tonelada == 4)
                return 30;
            else if (tonelada == 5)
                return 70;
            else
                return 110;
        }

        // Primeira cobertura: planta com 4 a 6 folhas.
        // Em solos com menos de 15% de argila, aplicar 50%.
        // Em solos com 15% ou mais de argila, aplicar a dose total.
        public double NPrimeiraCoberturaSorgo(
            double tonelada,
            double teorArgila)
        {
            double dose = NCcoberturaSorgo(tonelada);

            if (teorArgila < 15)
                return dose * 0.50;

            return dose;
        }

        // Segunda cobertura: planta com 8 a 10 folhas.
        // Aplicada somente quando o teor de argila é menor que 15%.
        public double NSegundaCoberturaSorgo(
            double tonelada,
            double teorArgila)
        {
            if (teorArgila >= 15)
                return 0;

            double dose = NCcoberturaSorgo(tonelada);

            return dose * 0.50;
        }
    }
}
