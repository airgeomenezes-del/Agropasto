
namespace Backend.Services
{
    public class AdubacaoMandiocaFundacao
    {
        // Fósforo (P2O5) na semeadura (kg/ha)
        public double FMandioca(string exigencia, double tonelada)
        {
            if (tonelada == 20)
                return exigencia == "Alto" ? 30 : 60;
            else
                return exigencia == "Alto" ? 40 : 80;
        }

        // Potássio (K2O) na semeadura (kg/ha)
        public double KMandioca(string exigencia, double tonelada)
        {
            if (tonelada == 20)
                return exigencia == "Alto" ? 20 : 40;
            else
                return exigencia == "Alto" ? 30 : 60;
        }
    }

    public class AdubacaoMandiocaCobertura
    {
        // Nitrogênio total em cobertura (kg/ha)
        public double NCcoberturaMandioca(double tonelada)
        {
            if (tonelada == 20)
                return 50;
            else
                return 80;
        }

        // Potássio total em cobertura (kg/ha)
        public double KMandioca(string exigencia, double tonelada)
        {
            if (tonelada == 20)
                return exigencia == "Alto" ? 20 : 40;
            else
                return exigencia == "Alto" ? 30 : 60;
        }

        // Primeira aplicação de N:
        // 30 dias após a brotação.
        // Em solo com menos de 15% de argila,
        // aplica 50% da dose.
        public double NPrimeiraCobertura(
            double tonelada,
            double teorArgila)
        {
            double dose = NCcoberturaMandioca(tonelada);

            if (teorArgila < 15)
                return dose * 0.50;

            return dose;
        }

        // Segunda aplicação de N:
        // 60 dias após a brotação, quando
        // o teor de argila for inferior a 15%.
        public double NSegundaCobertura(
            double tonelada,
            double teorArgila)
        {
            double dose = NCcoberturaMandioca(tonelada);

            if (teorArgila < 15)
                return dose * 0.50;

            return 0;
        }

        // Primeira aplicação de K2O:
        // 30 dias após a brotação.
        public double KPrimeiraCobertura(
            string exigencia,
            double tonelada,
            double teorArgila)
        {
            double dose = KMandioca(exigencia, tonelada);

            if (teorArgila < 15)
                return dose * 0.50;

            return dose;
        }

        // Segunda aplicação de K2O:
        // 60 dias após a brotação, quando
        // o teor de argila for inferior a 15%.
        public double KSegundaCobertura(
            string exigencia,
            double tonelada,
            double teorArgila)
        {
            double dose = KMandioca(exigencia, tonelada);

            if (teorArgila < 15)
                return dose * 0.50;

            return 0;
        }
    }
}
